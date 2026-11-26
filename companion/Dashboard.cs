using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed class Dashboard : Form {
    readonly Label connection=new Label();
    readonly Label result=new Label();
    readonly TextBox repo=new TextBox();
    readonly Button update=new Button();
    readonly string folder=AppDomain.CurrentDomain.BaseDirectory;
    public Dashboard(string endpoint, Action quit) {
        Text="WoWSnap"; Font=new Font("Segoe UI",10); ClientSize=new Size(492,310);
        MinimumSize=Size; FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;
        AddLabel("Verbindung",18,14,22);
        connection.SetBounds(18,42,455,25); Controls.Add(connection); Relay("Wird geprüft …");
        AddLabel(endpoint,18,69,25);
        AddLabel("GitHub-Repository (Besitzer/Projekt)",18,112,26);
        repo.SetBounds(18,143,283,28); Controls.Add(repo);
        string source=Path.Combine(folder,"repository.txt");
        if(File.Exists(source))repo.Text=File.ReadAllText(source).Trim();
        update.Text="WoWSnap aktualisieren";update.SetBounds(311,141,161,32);Controls.Add(update);
        update.Click+=async delegate {
            string value=repo.Text.Trim();
            if(!Regex.IsMatch(value,@"\A[A-Za-z0-9-]+/[A-Za-z0-9_.-]+\z")){result.Text="Bitte das GitHub-Repository im Format Besitzer/Projekt eingeben.";return;}
            update.Enabled=false;repo.Enabled=false;result.Text="Release wird geprüft …";
            try {
                File.WriteAllText(source,value);
                string message=await Task.Run(()=>RunUpdate(value));
                if(message.StartsWith("RESTART ",StringComparison.Ordinal)){
                    var version=Version.Parse(message.Substring(8));
                    var next=Path.Combine(folder,"WoWSnap-"+version+".exe");
                    Process.Start(next,"--after "+Process.GetCurrentProcess().Id);
                    quit();
                    return;
                }
                result.Text=message;
            } catch(Exception e){result.Text=e.Message;}
            finally{if(!IsDisposed){update.Enabled=true;repo.Enabled=true;}}
        };
        result.SetBounds(18,185,453,67);Controls.Add(result);
        var hide=new Button{Text="Im Hintergrund"};hide.SetBounds(18,258,158,34);Controls.Add(hide);
        hide.Click+=delegate{Hide();};
        var invite=new Button{Text="Freund einladen"};invite.SetBounds(183,258,164,34);Controls.Add(invite);
        invite.Click+=delegate{SetupWindow.Invite(this);};
        var exit=new Button{Text="Beenden"};exit.SetBounds(356,258,116,34);Controls.Add(exit);
        exit.Click+=delegate{quit();};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
    }
    void AddLabel(string text,int x,int y,int height){var l=new Label{Text=text};l.SetBounds(x,y,451,height);Controls.Add(l);}
    public void Relay(string message){connection.Text=message;}
    public void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
    string RunUpdate(string repository){
        var script=Path.Combine(folder,"Update-Addon.ps1");
        var cmd=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+script+"\" -Repository "+repository+" -AppVersion "+typeof(Dashboard).Assembly.GetName().Version.ToString(3));
        cmd.UseShellExecute=false;cmd.CreateNoWindow=true;cmd.RedirectStandardOutput=true;cmd.RedirectStandardError=true;
        cmd.StandardOutputEncoding=Encoding.UTF8;
        using(var p=Process.Start(cmd)){
            var error=p.StandardError.ReadToEndAsync();
            string output=p.StandardOutput.ReadToEnd();p.WaitForExit();
            return output.Trim().Length>0?output.Trim():error.Result.Trim();
        }
    }
}
