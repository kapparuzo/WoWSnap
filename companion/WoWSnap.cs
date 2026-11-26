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
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int left,top,right,bottom; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc,uint flags);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    readonly Dashboard dashboard;
    readonly Viewer viewer=new Viewer();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Timer timer=new Timer();
    readonly JavaScriptSerializer json=new JavaScriptSerializer();
    readonly HttpClient http=new HttpClient(new HttpClientHandler { AllowAutoRedirect=false });
    readonly Bitmap strip=new Bitmap(300,1);
    IntPtr game; int armed=-1, draftId=-1, lastMode, lastSeq, lastPeer, epoch;
    byte[] draft;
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
        dashboard=new Dashboard(url.GetLeftPart(UriPartial.Authority),ExitThread); dashboard.Open();
        tray.DoubleClick+=delegate{dashboard.Open();};
        tray.ContextMenu=new ContextMenu(new[]{new MenuItem("Fenster öffnen",delegate{dashboard.Open();}),new MenuItem("Beenden",delegate {ExitThread();})});
        timer.Interval=100; timer.Tick+=delegate {try { Tick(); } catch(Exception e) {Reset(); tray.Text="WoWSnap: "+e.GetType().Name;} }; timer.Start();
    }
    void CloseView() {
        epoch++; viewer.Hide();
        var image=viewer.BackgroundImage; viewer.BackgroundImage=null;
        if(image!=null) image.Dispose();
    }
    void Reset() { armed=-1; if(lastMode==3||lastMode==4) CloseView(); lastMode=0; }
    static bool IsGame(IntPtr h) {
        int pid; GetWindowThreadProcessId(h,out pid);
        using(var p=Process.GetProcessById(pid)) return p.ProcessName.Equals("Wow",StringComparison.OrdinalIgnoreCase);
    }
    int[] Read(Point pos) {
        using(var g=Graphics.FromImage(strip)) g.CopyFromScreen(pos.X,pos.Y+3,0,0,strip.Size);
        Color a=strip.GetPixel(2,0),b=strip.GetPixel(6,0),c=strip.GetPixel(10,0);
        if(a.R<185||a.B<185||a.G>75||b.R>75||b.G<185||b.B<185||c.R<185||c.G<185||c.B>75) return new int[9];
        int[] bytes=new int[9];
        for(int i=0;i<72;i++) if(strip.GetPixel(14+i*4,0).R>127) bytes[i/8]|=1<<(i%8);
        return bytes;
    }
    void Capture(IntPtr h,Rect r,int seq) {
        int w=r.right,hgt=r.bottom;
        if(w<1280||hgt<720){Notice("Spielfenster muss mindestens 1280 × 720 groß sein.");return;}
        using(var frame=new Bitmap(w,hgt)) {
            using(var g=Graphics.FromImage(frame)){
                var dc=g.GetHdc();
                try {if(!PrintWindow(h,dc,3)) throw new Exception("Fensteraufnahme fehlgeschlagen.");}
                finally {g.ReleaseHdc(dc);}
            }
            using(var stream=new MemoryStream()){frame.Save(stream,ImageFormat.Jpeg);draft=stream.ToArray();draftId=seq;}
        }
    }
    async Task Send(int peer,byte[] data) {
        sending=true;
        try {using(var body=new ByteArrayContent(data)){
            body.Headers.ContentType=new MediaTypeHeaderValue("image/jpeg");
            using(var r=await http.PostAsync("send/"+peer,body)){r.EnsureSuccessStatusCode();}
        } Notice("Snap an Kontakt "+peer+" übertragen.");}
        catch(Exception e){ Notice("Versand fehlgeschlagen: "+e.Message); }
        finally { sending=false; }
    }
    static async void Observe(Task task) { try { await task; } catch(Exception e){ Trace.TraceError(e.Message); } }
    async Task<Item[]> Inbox() { return json.Deserialize<Item[]>(await http.GetStringAsync("inbox")); }
    async Task Poll() {
        polling=true;
        try {var items=await Inbox(); dashboard.Relay("Verbunden · Eingang: "+items.Length); tray.Text="WoWSnap verbunden"; if(items.Length>0 && announced!=items[0].id){announced=items[0].id;Notice("Neuer Snap – im Addon Eingang öffnen.");}}
        catch(HttpRequestException){dashboard.Relay("Verbindung oder Zugang fehlgeschlagen");tray.Text="WoWSnap: Relay nicht erreichbar oder Zugang ungültig";}
        catch(TaskCanceledException){dashboard.Relay("Relay antwortet nicht");tray.Text="WoWSnap: Relay-Zeitüberschreitung";}
        finally {polling=false;}
    }
    async Task Open(int version) {
        try {
            var items=await Inbox();
            if(epoch!=version)return;
            if(items.Length==0){Notice("Posteingang leer.");return;}
            using(var r=await http.PostAsync("open/"+items[0].id,null)){
                r.EnsureSuccessStatusCode();
                var bytes=await r.Content.ReadAsByteArrayAsync();
                if(epoch!=version)return;
                using(var stream=new MemoryStream(bytes))
                using(var image=Image.FromStream(stream)){viewer.BackgroundImage=new Bitmap(image);}
            }
        } catch(Exception e){Notice("Öffnen fehlgeschlagen: "+e.Message);}
    }
    void Tick() {
        if(!polling && DateTime.UtcNow>=nextPoll){nextPoll=DateTime.UtcNow.AddSeconds(8);Observe(Poll());}
        var h=GetForegroundWindow();
        if(h==IntPtr.Zero || (game!=h && !IsGame(h))){Reset();return;}
        game=h; Point origin=Point.Empty; Rect rect;
        if(!ClientToScreen(h,ref origin)||!GetClientRect(h,out rect)){Reset();return;}
        var v=Read(origin);int mode=v[0],seq=v[1],peer=v[2];
        bool changed=mode!=lastMode||seq!=lastSeq||peer!=lastPeer;
        if((lastMode==3||lastMode==4) && mode!=lastMode)CloseView();
        if(mode==0 && (lastMode==4 || lastMode==2)){draft=null; draftId=-1;}
        if(changed && mode==1){armed=seq;draft=null;draftId=-1;}
        if(armed>=0 && mode!=1){int id=armed;armed=-1;if(mode==0)Capture(h,rect,id);}
        if(changed && mode==2 && !sending){
            if(draftId==seq && draft!=null) Observe(Send(peer,draft));
            else Notice("Keine passende Aufnahme. Bitte erneut aufnehmen.");
        }
        if(mode==3 || mode==4){
            int x=v[3]*256+v[4],y=v[5]*256+v[6],w=v[7]*256+v[8];
            if(w>0 && x+w<=rect.right+1 && y+w*9/16<=rect.bottom+1){
                viewer.Bounds=new Rectangle(origin.X+x,origin.Y+y,w,Math.Max(1,w*9/16));
                if(mode==4 && changed && draftId==seq && draft!=null){
                    using(var stream=new MemoryStream(draft))
                    using(var img=Image.FromStream(stream))viewer.BackgroundImage=new Bitmap(img);
                }
                if(mode==3 && changed && openedSeq!=seq){openedSeq=seq;epoch++;Observe(Open(epoch));}
                if(viewer.BackgroundImage!=null && !viewer.Visible)viewer.Show();
            }else viewer.Hide();
        }
        lastMode=mode;lastSeq=seq;lastPeer=peer;
    }
    protected override void ExitThreadCore(){timer.Stop();dashboard.Dispose();tray.Visible=false;viewer.Dispose();tray.Dispose();strip.Dispose();http.Dispose();base.ExitThreadCore();}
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
