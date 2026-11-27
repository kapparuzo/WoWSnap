using System;
using System.Diagnostics;
using System.Drawing;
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
    static readonly Color Canvas=Color.FromArgb(23,20,29);
    static readonly Color Surface=Color.FromArgb(43,36,50);
    static readonly Color Ink=Color.FromArgb(250,241,246);
    static readonly Color Muted=Color.FromArgb(210,190,205);
    static readonly Color Accent=Color.FromArgb(255,169,207);
    readonly Label connection=new Label();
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
        ClientSize=new Size(514,400);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;

        LabelAt(this,"WoWSnap",24,15,285,40,22,Ink);
        homeTab=ActionButton(this,"Übersicht",24,66,112,34,false);
        settingsTab=ActionButton(this,"Einstellungen",143,66,137,34,false);
        home=new Panel{Bounds=new Rectangle(24,112,466,224)};
        settings=new Panel{Bounds=home.Bounds};
        Controls.Add(home);
        Controls.Add(settings);
        homeTab.Click+=delegate{ShowSettings(false);};
        settingsTab.Click+=delegate{ShowSettings(true);};

        var inbox=new Panel{BackColor=Surface,Bounds=new Rectangle(0,0,466,116)};
        home.Controls.Add(inbox);
        LabelAt(inbox,"Snap-Eingang",15,8,420,29,15,Ink);
        connection.SetBounds(16,43,432,27);
        connection.AutoEllipsis=true;
        connection.ForeColor=Accent;
        inbox.Controls.Add(connection);
        Relay("Verbindung wird geprüft …");
        LabelAt(inbox,"Snaps öffnest du im WoWSnap-Fenster in WoW.",16,76,431,25,10,Muted);
        var invite=ActionButton(home,"Freund einladen",0,128,158,38,true);
        invite.Click+=delegate{SetupWindow.Invite(this);};

        LabelAt(settings,"Relay-Adresse",0,0,453,24,10,Ink);
        var address=new TextBox{Text=endpoint,BackColor=Surface,ForeColor=Ink,AccessibleName="Relay-Adresse"};
        address.SetBounds(0,28,268,29);
        settings.Controls.Add(address);
        var changeRelay=ActionButton(settings,"Relay wechseln",278,25,188,34,true);
        LabelAt(settings,"GitHub-Repository",0,74,453,23,10,Ink);
        repo.SetBounds(0,102,268,29);
        repo.BackColor=Surface;
        repo.ForeColor=Ink;
        repo.AccessibleName="GitHub-Repository";
        settings.Controls.Add(repo);
        string source=Path.Combine(folder,"repository.txt");
        if(File.Exists(source))repo.Text=File.ReadAllText(source).Trim();
        update=ActionButton(settings,"WoWSnap aktualisieren",278,99,188,34,true);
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
        result.SetBounds(0,149,466,66);
        result.ForeColor=Muted;
        settings.Controls.Add(result);

        var hide=ActionButton(this,"Im Hintergrund",24,350,158,34,false);
        hide.Click+=delegate{Hide();};
        var exit=ActionButton(this,"Beenden",372,350,118,34,false);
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

    public void Relay(string message){connection.Text=message;}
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
