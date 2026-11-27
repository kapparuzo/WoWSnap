using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

sealed class InboxPanel : Form {
    sealed class InboxRow : Button {
        public InboxRow() { SetStyle(ControlStyles.Selectable,false); }
    }

    const int NoActivateStyle=0x08000000;
    const int ToolWindowStyle=0x00000080;
    const int MouseActivateMessage=0x0021;
    const int MouseNoActivate=3;

    static readonly Color Canvas=Color.FromArgb(23,20,29);
    static readonly Color Surface=Color.FromArgb(43,36,50);
    static readonly Color Ink=Color.FromArgb(250,241,246);
    static readonly Color Muted=Color.FromArgb(210,190,205);
    static readonly Color Accent=Color.FromArgb(255,169,207);

    readonly FlowLayoutPanel rows=new FlowLayoutPanel();
    readonly Label status=new Label();
    readonly Action<string> open;
    List<KeyValuePair<string,string>> displayed=new List<KeyValuePair<string,string>>();

    public InboxPanel(Action<string> onOpen) {
        open=onOpen;
        Text="WoWSnap Posteingang";
        ShowInTaskbar=false;
        TopMost=true;
        FormBorderStyle=FormBorderStyle.None;
        BackColor=Canvas;
        ForeColor=Ink;
        Padding=new Padding(10);

        var title=new Label {
            Text="Posteingang", AutoSize=false, Height=24,
            Dock=DockStyle.Top, ForeColor=Accent
        };
        rows.Dock=DockStyle.Fill;
        rows.FlowDirection=FlowDirection.TopDown;
        rows.WrapContents=false;
        rows.AutoScroll=true;
        rows.ClientSizeChanged+=delegate { ResizeRows(); };
        status.AutoEllipsis=true;
        status.Dock=DockStyle.Fill;
        status.ForeColor=Muted;
        status.TextAlign=ContentAlignment.MiddleCenter;
        Controls.Add(rows);
        Controls.Add(status);
        Controls.Add(title);
        SetStatus("Posteingang wird geladen …");
    }

    // The list accepts mouse input while keyboard input remains with WoW.
    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams {
        get {
            var parameters=base.CreateParams;
            parameters.ExStyle |= NoActivateStyle | ToolWindowStyle;
            return parameters;
        }
    }

    protected override void WndProc(ref Message message) {
        if(message.Msg==MouseActivateMessage){
            message.Result=(IntPtr)MouseNoActivate;
            return;
        }
        base.WndProc(ref message);
    }

    public void SetStatus(string message) {
        rows.Hide();
        ClearRows();
        displayed.Clear();
        status.Text=message;
        status.Show();
    }

    public void SetItems(Item[] items) {
        var next=new List<KeyValuePair<string,string>>();
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var item in items ?? new Item[0]){
            Guid id;
            if(item!=null && Guid.TryParseExact(item.id,"D",out id) && seen.Add(item.id))
                next.Add(new KeyValuePair<string,string>(item.id,SenderName(item.from)));
        }
        if(next.Count==0){
            SetStatus("Noch keine neuen Snaps.");
            return;
        }
        if(displayed.SequenceEqual(next))return;

        Point scroll=rows.AutoScrollPosition;
        rows.SuspendLayout();
        try {
            ClearRows();
            foreach(var item in next)AddRow(item.Key,item.Value);
            displayed=next;
            status.Hide();
            rows.Show();
            ResizeRows();
        } finally {
            rows.ResumeLayout();
        }
        rows.AutoScrollPosition=new Point(-scroll.X,-scroll.Y);
    }

    static string SenderName(string sender) {
        int seat;
        return int.TryParse(sender,NumberStyles.None,CultureInfo.InvariantCulture,out seat) && seat>=1 && seat<=254
            ? "Spieler "+seat : "Unbekannter Spieler";
    }

    void AddRow(string id,string from) {
        var row=new InboxRow {
            Text=from+"  ·  Neu",
            AccessibleName="Neuen Snap von "+from+" öffnen",
            FlatStyle=FlatStyle.Flat, TextAlign=ContentAlignment.MiddleLeft,
            BackColor=Surface, ForeColor=Ink, AutoEllipsis=true,
            Margin=new Padding(0,0,0,4), Height=28, TabStop=false,
            UseVisualStyleBackColor=false
        };
        row.FlatAppearance.BorderColor=Surface;
        row.Click+=delegate { open(id); };
        rows.Controls.Add(row);
    }

    void ClearRows() {
        while(rows.Controls.Count>0)rows.Controls[0].Dispose();
    }

    void ResizeRows() {
        int width=Math.Max(1,rows.ClientSize.Width-SystemInformation.VerticalScrollBarWidth);
        foreach(Control row in rows.Controls)row.Width=width;
    }
}
