using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Script.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class Dashboard : Form {
    static readonly Color Canvas=Color.FromArgb(16,19,18);
    static readonly Color Surface=Color.FromArgb(32,42,38);
    static readonly Color Ink=Color.FromArgb(249,250,239);
    static readonly Color Muted=Color.FromArgb(174,191,182);
    static readonly Color Accent=Color.FromArgb(255,227,106);
    static readonly Color Shell=Color.FromArgb(173,228,212);
    readonly Label connection=new Label();
    readonly Label count=new Label();
    readonly Label result=new Label();
    readonly TextBox repo=new TextBox();
    readonly Button update;
    readonly Button homeTab;
    readonly Button settingsTab;
    readonly Panel home;
    readonly Panel settings;
    readonly string folder=AppDomain.CurrentDomain.BaseDirectory;

    public Dashboard(string endpoint, Action quit) {
        Text="WoWSnap";
        Font=new Font("Segoe UI",10);
        BackColor=Canvas;
        ForeColor=Ink;
        ClientSize=new Size(374,636);
        FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;

        LabelAt(this,"WoWSnap",32,74,302,55,29,Ink);
        homeTab=ActionButton(this,"Übersicht",32,140,150,38,false);
        settingsTab=ActionButton(this,"Einstellungen",192,140,150,38,false);
        home=new Panel{Bounds=new Rectangle(32,197,310,338)};
        settings=new Panel{Bounds=home.Bounds};
        Controls.Add(home);
        Controls.Add(settings);
        homeTab.Click+=delegate{ShowSettings(false);};
        settingsTab.Click+=delegate{ShowSettings(true);};

        var inbox=new Panel{BackColor=Surface,Bounds=new Rectangle(0,0,310,221)};
        home.Controls.Add(inbox);
        LabelAt(inbox,"Snap-Eingang",18,16,274,30,15,Shell);
        count.SetBounds(15,51,280,80);
        count.Font=new Font("Segoe UI",51,FontStyle.Bold);
        count.ForeColor=Accent;
        inbox.Controls.Add(count);
        LabelAt(inbox,"Neue Snaps",18,137,274,25,11,Ink);
        connection.SetBounds(18,178,275,27);
        connection.AutoEllipsis=true;
        connection.ForeColor=Muted;
        connection.AccessibleName="Verbindungsstatus";
        inbox.Controls.Add(connection);
        Relay("Verbindung wird geprüft …");
        LabelAt(home,"Snaps öffnest du in WoW.",0,233,308,28,10,Muted);
        var invite=ActionButton(home,"Freund einladen",0,274,310,45,true);
        invite.Click+=delegate{SetupWindow.Invite(this);};

        LabelAt(settings,"Relay-Adresse",0,0,310,25,12,Shell);
        var address=new TextBox{Text=endpoint,BackColor=Surface,ForeColor=Ink,AccessibleName="Relay-Adresse"};
        address.SetBounds(0,32,310,30);
        settings.Controls.Add(address);
        var changeRelay=ActionButton(settings,"Relay wechseln",0,70,310,37,false);
        LabelAt(settings,"GitHub-Repository",0,130,310,25,12,Shell);
        repo.SetBounds(0,162,310,30);
        repo.BackColor=Surface;
        repo.ForeColor=Ink;
        repo.AccessibleName="GitHub-Repository";
        settings.Controls.Add(repo);
        string source=Path.Combine(folder,"repository.txt");
        if(File.Exists(source))repo.Text=File.ReadAllText(source).Trim();
        update=ActionButton(settings,"WoWSnap aktualisieren",0,200,310,42,true);
        update.Click+=async delegate {
            string value=repo.Text.Trim();
            if(!Regex.IsMatch(value,@"\A[A-Za-z0-9-]+/[A-Za-z0-9_.-]+\z")){
                result.Text="GitHub-Repository im Format Besitzer/Projekt eingeben.";
                return;
            }
            update.Enabled=false;
            repo.Enabled=false;
            changeRelay.Enabled=false;
            result.Text="Release wird geprüft …";
            try {
                File.WriteAllText(source,value);
                string message=await Task.Run(()=>RunUpdate(value));
                if(IsDisposed)return;
                if(message.StartsWith("RESTART ",StringComparison.Ordinal)){
                    var version=Version.Parse(message.Substring(8));
                    var next=Path.Combine(folder,"WoWSnap-"+version+".exe");
                    Process.Start(next,"--after "+Process.GetCurrentProcess().Id);
                    quit();
                    return;
                }
                result.Text=message;
            } catch(Exception e){
                if(!IsDisposed)result.Text=e.Message;
            } finally {
                if(!IsDisposed){update.Enabled=true;repo.Enabled=true;changeRelay.Enabled=true;}
            }
        };
        changeRelay.Click+=async delegate {
            update.Enabled=false;
            changeRelay.Enabled=false;
            address.Enabled=false;
            result.Text="Relay und Zugang werden geprüft …";
            try {
                var next=ParseRelayAddress(address.Text);
                if(next.Equals(ParseRelayAddress(endpoint))){
                    result.Text="Diese Relay-Adresse ist bereits aktiv.";
                    return;
                }
                await VerifyAndSaveRelay(next,Path.Combine(folder,"peer.json"));
                if(IsDisposed)return;
                Process.Start(Application.ExecutablePath,"--after "+Process.GetCurrentProcess().Id);
                quit();
            }catch(Exception e){
                if(!IsDisposed)result.Text=e.Message;
            }finally{
                if(!IsDisposed){update.Enabled=true;changeRelay.Enabled=true;address.Enabled=true;}
            }
        };
        result.SetBounds(0,256,310,77);
        result.ForeColor=Muted;
        settings.Controls.Add(result);

        var hide=ActionButton(this,"Im Hintergrund",32,548,150,36,false);
        hide.Click+=delegate{Hide();};
        var exit=ActionButton(this,"Beenden",192,548,150,36,false);
        exit.Click+=delegate{quit();};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
        };
        ShowSettings(false);
    }

    internal static Uri ParseRelayAddress(string text){
        Uri address;
        if(!Uri.TryCreate(text.Trim(),UriKind.Absolute,out address) ||
           (address.Scheme!="https" && !(address.IsLoopback && address.Scheme=="http")) ||
           address.Query.Length!=0 || address.Fragment.Length!=0 || address.UserInfo.Length!=0)
            throw new ArgumentException("Gib eine HTTPS-Adresse ohne Zugangsdaten ein. HTTP ist lokal möglich.");
        return new Uri(address.AbsoluteUri.TrimEnd('/')+"/");
    }

    internal static async Task VerifyAndSaveRelay(Uri address,string configPath){
        var serializer=new JavaScriptSerializer();
        var config=serializer.Deserialize<Config>(File.ReadAllText(configPath));
        await VerifyRelayAccess(address,config.token).ConfigureAwait(false);
        config.url=address.AbsoluteUri;
        string temp=configPath+"."+Guid.NewGuid()+".tmp";
        try{
            File.WriteAllText(temp,serializer.Serialize(config));
            File.Replace(temp,configPath,null);
        }finally{File.Delete(temp);}
    }

    internal static async Task VerifyRelayAccess(Uri address,string token){
        var serializer=new JavaScriptSerializer();
        using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false})){
            client.Timeout=TimeSpan.FromSeconds(8);
            try{
                using(var request=new HttpRequestMessage(HttpMethod.Get,new Uri(address,"inbox"))){
                    request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
                    using(var response=await client.SendAsync(request).ConfigureAwait(false)){
                        if(response.StatusCode==HttpStatusCode.Unauthorized||response.StatusCode==HttpStatusCode.Forbidden)
                            throw new InvalidOperationException("Der Relay hat deinen Zugang abgelehnt.");
                        if(!response.IsSuccessStatusCode)throw new HttpRequestException();
                        var inbox=serializer.Deserialize<Item[]>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                        if(inbox==null)throw new InvalidOperationException("Der Server hat keinen gültigen WoWSnap-Eingang geliefert.");
                    }
                }
            }catch(HttpRequestException){throw new InvalidOperationException("Der Relay ist nicht erreichbar oder antwortet fehlerhaft.");}
            catch(TaskCanceledException){throw new InvalidOperationException("Der Relay hat nicht rechtzeitig geantwortet.");}
            catch(ArgumentException){throw new InvalidOperationException("Der Server hat keinen gültigen WoWSnap-Eingang geliefert.");}
        }
    }

    void ShowSettings(bool show){
        home.Visible=!show;
        settings.Visible=show;
        homeTab.BackColor=show?Surface:Accent;
        homeTab.ForeColor=show?Ink:Canvas;
        settingsTab.BackColor=show?Accent:Surface;
        settingsTab.ForeColor=show?Canvas:Ink;
    }

    static void LabelAt(Control parent,string text,int x,int y,int width,int height,int size,Color color){
        var label=new Label{Text=text,ForeColor=color,AutoEllipsis=true};
        if(size!=10)label.Font=new Font("Segoe UI",size,FontStyle.Bold);
        label.SetBounds(x,y,width,height);
        parent.Controls.Add(label);
    }

    static Button ActionButton(Control parent,string text,int x,int y,int width,int height,bool primary){
        var button=new Button{
            Text=text,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,
            BackColor=primary?Accent:Surface,ForeColor=primary?Canvas:Ink
        };
        button.FlatAppearance.BorderColor=primary?Accent:Surface;
        button.SetBounds(x,y,width,height);
        parent.Controls.Add(button);
        return button;
    }

    public void Relay(string message,int? unread=null){
        connection.Text=message;
        count.Text=unread.HasValue?unread.Value.ToString():"–";
        count.AccessibleName=unread.HasValue?unread.Value+" neue Snaps":"Anzahl neuer Snaps unbekannt";
    }

    protected override void WndProc(ref Message message){
        base.WndProc(ref message);
        if(message.Msg==0x84 && message.Result==(IntPtr)1){
            Point cursor=PointToClient(Cursor.Position);
            if(cursor.Y<65 || cursor.Y>ClientSize.Height-38)message.Result=(IntPtr)2;
        }
    }

    protected override void OnSizeChanged(EventArgs e){
        base.OnSizeChanged(e);
        if(ClientSize.Width<2 || ClientSize.Height<2)return;
        using(var silhouette=RoundedRectangle(ClientRectangle,42)){
            var previous=Region;
            Region=new Region(silhouette);
            if(previous!=null)previous.Dispose();
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e){
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        e.Graphics.Clear(Shell);
        var glass=Rectangle.Inflate(ClientRectangle,-8,-8);
        using(var path=RoundedRectangle(glass,34))
        using(var brush=new SolidBrush(Canvas))e.Graphics.FillPath(brush,path);

        int center=ClientSize.Width/2;
        using(var speaker=RoundedRectangle(new Rectangle(center-23,31,46,6),3))
        using(var brush=new SolidBrush(Surface))e.Graphics.FillPath(brush,speaker);
        using(var brush=new SolidBrush(Shell))e.Graphics.FillEllipse(brush,center+35,30,8,8);

        // An original pear-shaped handset mark in the lower bezel.
        int chin=ClientSize.Height-30;
        using(var brush=new SolidBrush(Shell)){
            e.Graphics.FillEllipse(brush,center-7,chin-2,14,10);
            e.Graphics.FillEllipse(brush,center-4,chin-7,8,10);
            e.Graphics.FillEllipse(brush,center+1,chin-11,6,3);
        }
    }

    static GraphicsPath RoundedRectangle(Rectangle box,int radius){
        var path=new GraphicsPath();
        int diameter=Math.Min(radius*2,Math.Min(box.Width,box.Height));
        path.AddArc(box.Left,box.Top,diameter,diameter,180,90);
        path.AddArc(box.Right-diameter,box.Top,diameter,diameter,270,90);
        path.AddArc(box.Right-diameter,box.Bottom-diameter,diameter,diameter,0,90);
        path.AddArc(box.Left,box.Bottom-diameter,diameter,diameter,90,90);
        path.CloseFigure();
        return path;
    }
    public void Open(){Show();WindowState=FormWindowState.Normal;Activate();}

    string RunUpdate(string repository){
        var script=Path.Combine(folder,"Update-Addon.ps1");
        var cmd=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\" -Repository "+repository+" -AppVersion "+typeof(Dashboard).Assembly.GetName().Version.ToString(3));
        cmd.UseShellExecute=false;
        cmd.CreateNoWindow=true;
        cmd.RedirectStandardOutput=true;
        cmd.RedirectStandardError=true;
        cmd.StandardOutputEncoding=Encoding.UTF8;
        using(var p=Process.Start(cmd)){
            var error=p.StandardError.ReadToEndAsync();
            string output=p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return output.Trim().Length>0?output.Trim():error.Result.Trim();
        }
    }
}
