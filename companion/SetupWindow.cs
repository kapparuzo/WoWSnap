using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

sealed class SetupWindow : Form {
    internal static readonly string LocalApp=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WoWSnap");
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static readonly string[] addonFiles={"Bindings.xml","Bridge.lua","Core.lua","Import.html","Peer.lua","WoWSnap.toc"};
    readonly TextBox invite=new TextBox{UseSystemPasswordChar=true};
    readonly TextBox root=new TextBox{ReadOnly=true};
    readonly Label status=new Label{AccessibleName="Installationsstatus"};
    readonly Button install=new Button{Text="Installieren"};
    bool busy;
    internal SetupWindow(){
        Text="WoWSnap installieren"; Font=new Font("Segoe UI",10); ClientSize=new Size(515,282);
        BackColor=Color.FromArgb(23,20,29); ForeColor=Color.FromArgb(250,241,246);
        FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
        LabelAt("Persönliche Einladung",16);
        invite.AccessibleName="Persönliche Einladung"; invite.SetBounds(18,42,478,28);Controls.Add(invite);
        LabelAt("WoW Forever · AddOns-Ordner",86);
        root.AccessibleName="WoW Forever AddOns-Ordner"; root.SetBounds(18,112,379,28);Controls.Add(root);
        var browse=new Button{Text="Auswählen"};browse.SetBounds(401,110,96,30);Controls.Add(browse);
        browse.Click+=delegate {using(var picker=new FolderBrowserDialog{Description="Interface\\AddOns deiner Forever-Installation auswählen"}){if(picker.ShowDialog()==DialogResult.OK)root.Text=picker.SelectedPath;}};
        string standard=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"World of Warcraft","_forever_","Interface","AddOns");
        string saved=Path.Combine(LocalApp,"addon-path.txt");
        root.Text=File.Exists(saved)?Path.GetDirectoryName(File.ReadAllText(saved).Trim()):standard;
        status.SetBounds(18,152,477,75);Controls.Add(status);
        install.SetBounds(362,232,134,34);
        install.FlatStyle=FlatStyle.Flat; install.BackColor=Color.FromArgb(255,169,207); install.ForeColor=BackColor;Controls.Add(install);AcceptButton=install;
        install.Click+=async delegate {
            if(busy)return;
            try{
                var cfg=Decode(invite.Text.Trim());
                string dest=root.Text;
                if(!Directory.Exists(dest)||!String.Equals(Path.GetFileName(dest),"AddOns",StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Bitte den vorhandenen Interface\\AddOns-Ordner auswählen.");
                busy=true;
                install.Enabled=false;
                browse.Enabled=false;
                invite.Enabled=false;
                status.Text="Einladung und Serververbindung werden geprüft …";
                await Dashboard.VerifyRelayAccess(Dashboard.ParseRelayAddress(cfg.url),cfg.token);
                status.Text="WoWSnap wird installiert …";
                await Task.Run(()=>Install(cfg,dest));
                MessageBox.Show("Installiert. Falls WoW läuft, einmal /reload eingeben.","WoWSnap");
                Process.Start(Path.Combine(LocalApp,"WoWSnap.exe"));DialogResult=DialogResult.OK;
            }catch(Exception e){status.Text=e.Message;}finally{busy=false;install.Enabled=true;browse.Enabled=true;invite.Enabled=true;}
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy && DialogResult!=DialogResult.OK)e.Cancel=true;};
    }
    void LabelAt(string text,int y){var l=new Label{Text=text};l.SetBounds(18,y,475,23);Controls.Add(l);}
    static void Validate(Config c){
        Uri url;
        if(c==null||c.peer<1||c.peer>254||!Regex.IsMatch(c.token??"",@"\A[0-9a-f]{64}\z")||
            !Uri.TryCreate(c.url,UriKind.Absolute,out url)||url.Scheme!="https"||url.IsLoopback||
            url.UserInfo.Length!=0||url.Query.Length!=0||url.Fragment.Length!=0)
            throw new Exception("Die Einladung braucht einen gültigen Zugang und die erreichbare HTTPS-Adresse des Relays.");
    }
    internal static Config Decode(string text){
        if(text.Length>8192||!text.StartsWith("WS1."))throw new Exception("Bitte die vollständige WoWSnap-Einladung (WS1.…) einfügen.");
        Config cfg;
        try{cfg=json.Deserialize<Config>(Encoding.UTF8.GetString(Convert.FromBase64String(text.Substring(4))));}
        catch{throw new Exception("Die Einladung ist unvollständig.");}
        Validate(cfg);return cfg;
    }
    internal static void Invite(IWin32Window owner){
        try{
            using(var picker=new OpenFileDialog{Title="Persönlichen Zugang des Freundes wählen",Filter="Spielerzugang (peer.json)|peer.json"}){
                string group=Path.Combine(Path.GetDirectoryName(LocalApp),"WoWSnap-Testgruppe");
                if(Directory.Exists(group)){
                    picker.InitialDirectory=group;
                    string second=Path.Combine(group,"player-2","peer.json");
                    if(File.Exists(second))picker.FileName=second;
                }
                if(picker.ShowDialog(owner)!=DialogResult.OK)return;
                var cfg=json.Deserialize<Config>(File.ReadAllText(picker.FileName));
                var mine=json.Deserialize<Config>(File.ReadAllText(Path.Combine(LocalApp,"peer.json")));
                if(cfg.peer==mine.peer||cfg.token==mine.token)throw new Exception("Bitte den Zugang des Freundes auswählen. Dein eigener Zugang ist bereits vergeben.");
                // The host may have configured the public address after provisioning peers.
                Uri address;
                if(Uri.TryCreate(cfg.url,UriKind.Absolute,out address)&&address.IsLoopback)cfg.url=mine.url;
                Validate(cfg);
                Clipboard.SetText("WS1."+Convert.ToBase64String(Encoding.UTF8.GetBytes(json.Serialize(cfg))));
                MessageBox.Show(owner,"Einladung kopiert. Privat an diesen Freund senden.","WoWSnap");
            }
        }catch(Exception e){MessageBox.Show(owner,e.Message,"WoWSnap");}
    }
    internal static void Unpack(string stage){
        Directory.CreateDirectory(Path.Combine(stage,"WoWSnap"));
        foreach(string name in addonFiles)Extract(name,Path.Combine(stage,"WoWSnap",name));
        foreach(string name in new[]{"Install.ps1","Update-Addon.ps1"})Extract(name,Path.Combine(stage,name));
    }
    static void Extract(string name,string target){
        using(var input=typeof(SetupWindow).Assembly.GetManifestResourceStream("install."+name))
        using(var output=File.Create(target)){input.CopyTo(output);}
    }
    static void Install(Config cfg,string dest){
        string stage=Path.Combine(Path.GetTempPath(),"WoWSnap-"+Guid.NewGuid());
        try{
            Unpack(stage);
            File.Copy(Application.ExecutablePath,Path.Combine(stage,"WoWSnap.exe"));
            File.WriteAllText(Path.Combine(stage,"repository.txt"),"kapparuzo/WoWSnap");
            File.WriteAllText(Path.Combine(stage,"peer.json"),json.Serialize(cfg));
            var start=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+Path.Combine(stage,"Install.ps1")+"\" -AddonRoot \""+dest+"\""){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
            using(var p=Process.Start(start)){
                string error=p.StandardError.ReadToEnd();p.WaitForExit();
                if(p.ExitCode!=0)throw new Exception("Installation fehlgeschlagen. "+error.Split('\n')[0]);
            }
        }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
}
