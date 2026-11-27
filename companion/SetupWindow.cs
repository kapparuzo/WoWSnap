using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

sealed class SetupWindow : Form {
    static readonly Color Shell=Color.FromArgb(173,228,212);
    static readonly Color Screen=Color.FromArgb(16,19,18);
    static readonly Color Field=Color.FromArgb(34,43,40);
    static readonly Color Ink=Color.FromArgb(244,252,247);
    static readonly Color Accent=Color.FromArgb(255,227,106);
    internal static readonly string LocalApp=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WoWSnap");
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static readonly string[] addonFiles={"Bindings.xml","Bridge.lua","Core.lua","Import.html","Peer.lua","WoWSnap.toc"};
    readonly TextBox invite=new TextBox{UseSystemPasswordChar=true};
    readonly TextBox root=new TextBox{ReadOnly=true};
    readonly Label status=new Label{AccessibleName="Installationsstatus"};
    readonly Button install=new Button{Text="Installieren"};
    bool busy;
    internal SetupWindow(){
        Text="WoWSnap";
        Font=new Font("Segoe UI",10);
        AutoScaleMode=AutoScaleMode.Font;
        ClientSize=new Size(368,462);
        BackColor=Shell;
        ForeColor=Ink;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;

        var heading=LabelAt("WoWSnap einrichten",68);
        heading.Font=new Font(Font.FontFamily,19,FontStyle.Bold);
        heading.Height=44;
        heading.ForeColor=Accent;
        LabelAt("Persönliche Einladung",128);
        StyleField(invite,"Persönliche Einladung",153);
        LabelAt("WoW Forever · AddOns-Ordner",198);
        StyleField(root,"WoW Forever AddOns-Ordner",223);
        var browse=new Button{Text="Ordner auswählen"};
        browse.SetBounds(38,259,144,31);
        browse.FlatStyle=FlatStyle.Flat;
        browse.FlatAppearance.BorderColor=Shell;
        browse.FlatAppearance.MouseOverBackColor=Field;
        browse.BackColor=Screen;
        browse.ForeColor=Shell;
        Controls.Add(browse);
        browse.Click+=delegate {using(var picker=new FolderBrowserDialog{Description="Interface\\AddOns deiner Forever-Installation auswählen"}){if(picker.ShowDialog()==DialogResult.OK)root.Text=picker.SelectedPath;}};
        string standard=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"World of Warcraft","_forever_","Interface","AddOns");
        string saved=Path.Combine(LocalApp,"addon-path.txt");
        root.Text=File.Exists(saved)?Path.GetDirectoryName(File.ReadAllText(saved).Trim()):standard;
        status.SetBounds(38,307,292,58);
        status.BackColor=Screen;
        Controls.Add(status);
        install.SetBounds(38,382,292,38);
        install.FlatStyle=FlatStyle.Flat;
        install.FlatAppearance.BorderColor=Accent;
        install.FlatAppearance.MouseOverBackColor=Color.FromArgb(255,238,157);
        install.BackColor=Accent;
        install.ForeColor=Screen;
        Controls.Add(install);
        AcceptButton=install;
        ActiveControl=invite;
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
    Label LabelAt(string text,int y){
        var label=new Label{Text=text,BackColor=Screen};
        label.SetBounds(38,y,292,26);
        Controls.Add(label);
        return label;
    }
    void StyleField(TextBox field,string accessibleName,int y){
        field.AccessibleName=accessibleName;
        field.BackColor=Field;
        field.ForeColor=Ink;
        field.BorderStyle=BorderStyle.FixedSingle;
        field.SetBounds(38,y,292,28);
        Controls.Add(field);
    }
    protected override void OnPaintBackground(PaintEventArgs e){
        base.OnPaintBackground(e);
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int inset=Math.Max(1,ClientSize.Width/23);
        var screen=new Rectangle(inset,inset,ClientSize.Width-2*inset,ClientSize.Height-2*inset);
        using(var brush=new SolidBrush(Screen))
        using(var outline=RoundedRectangle(screen,inset*2))
            e.Graphics.FillPath(brush,outline);
        var speaker=new Rectangle(ClientSize.Width/2-inset,inset+inset/2,inset*2,Math.Max(3,inset/4));
        using(var brush=new SolidBrush(Shell))
        using(var outline=RoundedRectangle(speaker,speaker.Height/2))
            e.Graphics.FillPath(brush,outline);
    }
    static GraphicsPath RoundedRectangle(Rectangle bounds,int radius){
        int diameter=radius*2;
        var path=new GraphicsPath();
        path.AddArc(bounds.Left,bounds.Top,diameter,diameter,180,90);
        path.AddArc(bounds.Right-diameter,bounds.Top,diameter,diameter,270,90);
        path.AddArc(bounds.Right-diameter,bounds.Bottom-diameter,diameter,diameter,0,90);
        path.AddArc(bounds.Left,bounds.Bottom-diameter,diameter,diameter,90,90);
        path.CloseFigure();
        return path;
    }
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
