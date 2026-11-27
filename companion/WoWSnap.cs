using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class Viewer : Form {
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var p=base.CreateParams; p.ExStyle |= 0x08000000 | 0x00080000 | 0x20 | 0x80; return p; }
    }
    public Viewer() {
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true;
        Opacity=0.99; BackColor=Color.Black; BackgroundImageLayout=ImageLayout.Zoom;
    }
}
class Config { public string url {get;set;} public string token {get;set;} public int peer {get;set;} }
class Item { public string id {get;set;} public string from {get;set;} }
class Companion : ApplicationContext {
    const int InteractiveInboxMode = 5;
    const int IdleSampleMs = 100;
    // Stay within one Windows timer tick on machines with a 15.6 ms clock period.
    const int GameSampleMs = 15;
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc,uint flags);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    readonly Dashboard dashboard;
    readonly Viewer viewer=new Viewer();
    readonly Viewer sendStatus=new Viewer();
    readonly Label sendStatusLabel=new Label{
        Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,
        ForeColor=Color.FromArgb(250,241,246),BackColor=Color.FromArgb(23,20,29),
        AutoEllipsis=true
    };
    Task<byte[]> attemptedCapture;
    int attemptedPeer;
    readonly InboxPanel inboxPanel;
    bool openingSelection;
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Timer timer=new Timer();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    readonly HttpClient http=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false });
    readonly Bitmap strip=new Bitmap(300,1);
    readonly Graphics stripGraphics;
    IntPtr game; int armed=-1, draftId=-1, lastMode, lastSeq, lastPeer, epoch;
    Task<byte[]> draft;
    Task<byte[]> previewedDraft;
    bool sending,polling; int openedSeq=-1;
    string announced;
    DateTime nextPoll;
    void Notice(string message) { tray.Text=message.Length>63?message.Substring(0,63):message; tray.ShowBalloonTip(3000,"WoWSnap",message,ToolTipIcon.Info); }
    public Companion(Config cfg) {
        var url=new Uri(cfg.url.TrimEnd('/')+"/");
        if (url.Scheme!="https" && !(url.IsLoopback && url.Scheme=="http")) throw new Exception("Für entfernte Relays ist HTTPS erforderlich.");
        http.BaseAddress=url; http.Timeout=TimeSpan.FromSeconds(12);
        http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",cfg.token);
        tray.Icon=SystemIcons.Application; tray.Text="WoWSnap bereit"; tray.Visible=true;
        sendStatus.Controls.Add(sendStatusLabel);
        inboxPanel=new InboxPanel(OpenSelected);
        dashboard=new Dashboard(url.AbsoluteUri,ExitThread); dashboard.Open();
        tray.DoubleClick+=delegate{dashboard.Open();};
        tray.ContextMenu=new ContextMenu(new[]{new MenuItem("Fenster öffnen",delegate{dashboard.Open();}),new MenuItem("Beenden",delegate {ExitThread();})});
        stripGraphics=Graphics.FromImage(strip);
        timer.Interval=IdleSampleMs; timer.Tick+=delegate {try { Tick(); } catch(Exception e) {Reset(); tray.Text="WoWSnap: "+e.GetType().Name;} }; timer.Start();
    }
    void CloseView() {
        epoch++; viewer.Hide();
        inboxPanel.Hide();
        openingSelection=false;
        previewedDraft=null;
        var image=viewer.BackgroundImage; viewer.BackgroundImage=null;
        if(image!=null) image.Dispose();
    }
    void Reset() {
        armed=-1;
        sendStatus.Hide();
        if(IsViewMode(lastMode)) CloseView();
        lastMode=0;
        SetSampleInterval(IdleSampleMs);
    }
    static bool IsViewMode(int mode){
        return mode==3 || mode==4 || mode==InteractiveInboxMode;
    }
    void SetSampleInterval(int interval) {
        if(timer.Interval!=interval) timer.Interval=interval;
    }
    static bool IsGame(IntPtr h) {
        int pid; GetWindowThreadProcessId(h,out pid);
        using(var p=Process.GetProcessById(pid)) return p.ProcessName.Equals("Wow",StringComparison.OrdinalIgnoreCase);
    }
    int[] Read(Point pos) {
        stripGraphics.CopyFromScreen(pos.X,pos.Y+3,0,0,strip.Size);
        Color a=strip.GetPixel(2,0),b=strip.GetPixel(6,0),c=strip.GetPixel(10,0);
        if(a.R<185||a.B<185||a.G>75||b.R>75||b.G<185||b.B<185||c.R<185||c.G<185||c.B>75) return new int[9];
        int[] bytes=new int[9];
        for(int i=0;i<72;i++) if(strip.GetPixel(14+i*4,0).R>127) bytes[i/8]|=1<<(i%8);
        return bytes;
    }
    static byte[] Capture(IntPtr h,Rect r) {
        int w=r.right,hgt=r.bottom;
        if(w<1280||hgt<720)throw new InvalidOperationException("Spielfenster muss mindestens 1280 × 720 groß sein.");
        using(var frame=new Bitmap(w,hgt)) {
            using(var g=Graphics.FromImage(frame)){
                var dc=g.GetHdc();
                try {if(!PrintWindow(h,dc,3)) throw new Exception("Fensteraufnahme fehlgeschlagen.");}
                finally {g.ReleaseHdc(dc);}
            }
            using(var stream=new MemoryStream()){frame.Save(stream,ImageFormat.Jpeg);return stream.ToArray();}
        }
    }
    async Task ReportCaptureFailure(Task<byte[]> capture) {
        try { await capture; }
        catch(Exception e) { if(draft==capture&&!viewer.IsDisposed) Notice(e.Message); }
    }
    void StartSend(int peer,int shot){
        if(draft==null || draftId!=shot){
            sendStatusLabel.Text="Keine Aufnahme verfügbar. Bitte erneut aufnehmen.";
            Notice(sendStatusLabel.Text);
            return;
        }
        if(attemptedCapture==draft && attemptedPeer==peer)return;
        if(sending){
            sendStatusLabel.Text="Ein Snap wird gerade gesendet.";
            return;
        }
        attemptedCapture=draft;
        attemptedPeer=peer;
        sendStatusLabel.Text="Wird gesendet …";
        Observe(Send(peer,draft));
    }
    async Task Send(int peer,Task<byte[]> capture){
        sending=true;
        try {
            using(var body=new ByteArrayContent(await capture)){
                body.Headers.ContentType=new MediaTypeHeaderValue("image/jpeg");
                using(var response=await http.PostAsync("send/"+peer,body)){
                    response.EnsureSuccessStatusCode();
                }
            }
            if(!sendStatus.IsDisposed && attemptedCapture==capture){
                sendStatusLabel.Text="Gesendet";
                Notice("Snap übertragen.");
            }
        }catch(Exception){
            if(!sendStatus.IsDisposed && attemptedCapture==capture){
                sendStatusLabel.Text="Versand unbestätigt. Prüfe die Verbindung.";
                Notice(sendStatusLabel.Text);
            }
        }finally{sending=false;}
    }    static async void Observe(Task task) { try { await task; } catch(Exception e){ Trace.TraceError(e.Message); } }
    async Task<Item[]> Inbox() {
        using(var response=await http.GetAsync("inbox")){
            if(response.StatusCode==HttpStatusCode.Unauthorized||response.StatusCode==HttpStatusCode.Forbidden)
                throw new UnauthorizedAccessException("Der Relay hat den Zugang abgelehnt.");
            response.EnsureSuccessStatusCode();
            var items=json.Deserialize<Item[]>(await response.Content.ReadAsStringAsync());
            if(items==null)throw new InvalidOperationException("Ungültige Eingangsdaten.");
            return items;
        }
    }
    bool ShowsInboxList(int version){
        return !inboxPanel.IsDisposed && epoch==version && lastMode==InteractiveInboxMode &&
            !openingSelection && viewer.BackgroundImage==null;
    }
    async Task Poll() {
        polling=true;
        int version=epoch;
        try {
            var items=await Inbox();
            dashboard.Relay("Verbunden · Eingang: "+items.Length);
            tray.Text="WoWSnap verbunden";
            if(ShowsInboxList(version))inboxPanel.SetItems(items);
            if(items.Length>0 && announced!=items[0].id){
                announced=items[0].id;
                Notice("Neuer Snap – im Addon Posteingang öffnen.");
            }
        }
        catch(UnauthorizedAccessException){PollError(version,"Zugang vom Relay abgelehnt");}
        catch(HttpRequestException){PollError(version,"Relay nicht erreichbar");}
        catch(TaskCanceledException){PollError(version,"Relay antwortet nicht");}
        catch(InvalidOperationException){PollError(version,"Der Relay hat ungültige Eingangsdaten geliefert");}
        catch(ArgumentException){PollError(version,"Der Relay hat ungültige Eingangsdaten geliefert");}
        finally {polling=false;}
    }
    void PollError(int version,string message){
        if(dashboard.IsDisposed)return;
        dashboard.Relay(message);
        tray.Text="WoWSnap: "+message;
        if(ShowsInboxList(version))inboxPanel.SetStatus(message);
    }
    void OpenSelected(string id){
        Guid parsed;
        if(!ShowsInboxList(epoch) || GetForegroundWindow()!=game || !Guid.TryParseExact(id,"D",out parsed))return;
        openingSelection=true;
        inboxPanel.SetStatus("Wird geöffnet …");
        Observe(OpenSelection(parsed.ToString("D"),epoch));
    }
    async Task OpenSelection(string id,int version){
        try {
            await FetchImage(id,version);
        } catch(Exception e) {
            if(epoch==version && !inboxPanel.IsDisposed){
                inboxPanel.SetStatus(e is FileNotFoundException ? "Dieser Snap ist nicht mehr verfügbar." : "Der Snap konnte nicht geladen werden.");
                nextPoll=DateTime.UtcNow.AddSeconds(2);
            }
        } finally {
            if(epoch==version)openingSelection=false;
        }
    }
    async Task OpenLegacy(int version) {
        try {
            var items=await Inbox();
            if(epoch!=version)return;
            if(items.Length==0){Notice("Posteingang leer.");return;}
            Guid id;
            if(!Guid.TryParseExact(items[0].id,"D",out id))throw new InvalidOperationException("Ungültige Snap-ID.");
            await FetchImage(id.ToString("D"),version);
        } catch(Exception e){if(epoch==version)Notice("Öffnen fehlgeschlagen: "+e.Message);}
    }
    async Task FetchImage(string id,int version){
        using(var response=await http.PostAsync("open/"+id,null)){
            if(response.StatusCode==HttpStatusCode.NotFound)throw new FileNotFoundException();
            response.EnsureSuccessStatusCode();
            var bytes=await response.Content.ReadAsByteArrayAsync();
            await ShowImage(bytes,version);
        }
    }
    async Task ShowImage(byte[] bytes,int version) {
        if(epoch!=version||viewer.IsDisposed)return;
        var bitmap=await Task.Run(()=>{
            using(var stream=new MemoryStream(bytes))
            using(var image=Image.FromStream(stream))return new Bitmap(image);
        });
        if(epoch!=version||viewer.IsDisposed){bitmap.Dispose();return;}
        var previous=viewer.BackgroundImage;
        viewer.BackgroundImage=bitmap;
        if(previous!=null)previous.Dispose();
    }
    void Tick() {
        if(!polling && DateTime.UtcNow>=nextPoll){nextPoll=DateTime.UtcNow.AddSeconds(lastMode==InteractiveInboxMode?2:8);Observe(Poll());}
        var h=GetForegroundWindow();
        if(h==IntPtr.Zero || (game!=h && !IsGame(h))){Reset();return;}
        game=h; Point origin=Point.Empty; Rect rect;
        if(!ClientToScreen(h,ref origin)||!GetClientRect(h,out rect)||rect.right<strip.Width||rect.bottom<4){Reset();return;}
        SetSampleInterval(GameSampleMs);
        var v=Read(origin);int mode=v[0],seq=v[1],peer=v[2];
        bool changed=mode!=lastMode||seq!=lastSeq||peer!=lastPeer;
        if(IsViewMode(lastMode) && (mode!=lastMode || seq!=lastSeq))CloseView();
        if(mode==InteractiveInboxMode && changed){
            inboxPanel.SetStatus("Posteingang wird geladen …");
            nextPoll=DateTime.MinValue;
        }
        if(mode==0 && (lastMode==4 || lastMode==2)){draft=null; draftId=-1;}
        if(changed && mode==1){armed=seq;draft=null;draftId=-1;attemptedCapture=null;}
        if(armed>=0 && mode!=1){
            int id=armed;armed=-1;
            if(mode==0){
                draftId=id;
                draft=Task.Run(()=>Capture(h,rect));
                Observe(ReportCaptureFailure(draft));
            }
        }
        if(mode==2){
            if(changed)StartSend(peer,seq);
            int x=v[3]*256+v[4],y=v[5]*256+v[6],width=v[7]*256+v[8];
            int height=Math.Max(1,(int)Math.Round(width*32.0/464));
            if(width>0 && x+width<=rect.right+1 && y+height<=rect.bottom+1){
                var bounds=new Rectangle(origin.X+x,origin.Y+y,width,height);
                if(sendStatus.Bounds!=bounds)sendStatus.Bounds=bounds;
                if(!sendStatus.Visible)sendStatus.Show();
            }else sendStatus.Hide();
        }else if(sendStatus.Visible)sendStatus.Hide();
        if(IsViewMode(mode)){
            int x=v[3]*256+v[4],y=v[5]*256+v[6],w=v[7]*256+v[8];
            if(w>0 && x+w<=rect.right+1 && y+w*9/16<=rect.bottom+1){
                var bounds=new Rectangle(origin.X+x,origin.Y+y,w,Math.Max(1,w*9/16));
                if(viewer.Bounds!=bounds)viewer.Bounds=bounds;
                if(mode==4 && draftId==seq && draft!=null && draft!=previewedDraft && draft.Status==TaskStatus.RanToCompletion){
                    previewedDraft=draft;
                    epoch++;
                    Observe(ShowImage(draft.Result,epoch));
                }
                if(mode==3 && changed && openedSeq!=seq){openedSeq=seq;epoch++;Observe(OpenLegacy(epoch));}
                if(mode==InteractiveInboxMode && viewer.BackgroundImage==null){
                    if(inboxPanel.Bounds!=bounds)inboxPanel.Bounds=bounds;
                    if(!inboxPanel.Visible)inboxPanel.Show();
                }else{
                    inboxPanel.Hide();
                    if(viewer.BackgroundImage!=null && !viewer.Visible)viewer.Show();
                }
            }else{
                viewer.Hide();
                inboxPanel.Hide();
            }
        }
        lastMode=mode;lastSeq=seq;lastPeer=peer;
    }
    protected override void ExitThreadCore(){timer.Stop();CloseView();inboxPanel.Dispose();dashboard.Dispose();tray.Visible=false;viewer.Dispose();sendStatus.Dispose();tray.Dispose();stripGraphics.Dispose();strip.Dispose();http.Dispose();base.ExitThreadCore();}
    [STAThread] static void Main(string[] args){
        try {
            int previous;
            if(args.Length==2 && args[0]=="--after" && int.TryParse(args[1],out previous)){
                try { using(var process=Process.GetProcessById(previous)){if(!process.WaitForExit(20000))throw new Exception("Bitte WoWSnap schließen und erneut starten.");} }
                catch(ArgumentException){ /* Previous process already exited. */ }
            }
            SetProcessDPIAware();Application.EnableVisualStyles();
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"peer.json");
            if(!String.Equals(AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar),SetupWindow.LocalApp,StringComparison.OrdinalIgnoreCase)||!File.Exists(path)){
                using(var setup=new SetupWindow())setup.ShowDialog();
                return;
            }
            var cfg=new JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(path));
            bool first; using(var singleton=new System.Threading.Mutex(true,"Local\\WoWSnapCompanion",out first)){
                if(!first)return; Application.Run(new Companion(cfg));
            }
        }catch(Exception e){MessageBox.Show(e.Message,"WoWSnap");}
    }
}
