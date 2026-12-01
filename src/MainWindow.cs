using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TurtleIsle {
internal sealed class MainWindow : Form {
    internal readonly SceneView Scene;
    internal readonly Settings Preferences=new Settings();
    readonly Panel header=new Panel(),footer=new Panel();
    readonly Label status=new Label(),hint=new Label(),performance=new Label();
    readonly SoftButton feed=new SoftButton("投喂"),home=new SoftButton("回石头"),pause=new SoftButton("暂停");
    readonly SoftButton mode=new SoftButton("桌面陪伴"),menu=new SoftButton("设置"),close=new SoftButton("×"),minimize=new SoftButton("－");
    readonly Timer timer=new Timer();
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly Font titleFont=new Font("Microsoft YaHei UI",25,FontStyle.Bold);
    readonly Font subFont=new Font("Microsoft YaHei UI",9);
    readonly NotifyIcon tray=new NotifyIcon();
    double lastTick,lastMetrics;
    string lastStatus="";
    Point gardenLocation,desktopLocation;
    internal bool VerifyMode;
    internal MainWindow(bool use3D) {
        Scene=use3D?(SceneView)new OpenGlSceneView():new PondSceneView();
        Text="龟仔 · 一方水石，一只小龟";FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        BackColor=Color.FromArgb(242,241,231);AutoScaleMode=AutoScaleMode.None;KeyPreview=true;
        Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(Scene);Controls.Add(header);Controls.Add(footer);
        header.Paint+=PaintHeader;header.MouseDown+=DragWindow;footer.MouseDown+=DragWindow;
        header.Controls.Add(close);header.Controls.Add(minimize);close.Click+=delegate{Close();};
        minimize.Click+=delegate{WindowState=FormWindowState.Minimized;};
        InitializeFooter();InitializeTray();InitializeEvents();
        Scene.Brain.LowPower=Preferences.LowPower;
        Rectangle area=Screen.PrimaryScreen.WorkingArea;
        desktopLocation=new Point(area.Right-Preferences.DesktopWidth-24,area.Bottom-(int)(Preferences.DesktopWidth*.86)-20);
        gardenLocation=new Point(area.Left+(area.Width-Math.Min(960,area.Width-40))/2,area.Top+Math.Max(12,(area.Height-740)/2));
        if(Preferences.Left!=int.MinValue) {
            if(Preferences.Compact)desktopLocation=new Point(Preferences.Left,Preferences.Top);
            else gardenLocation=new Point(Preferences.Left,Preferences.Top);
        }
        ApplyLayout();timer.Interval=83;timer.Tick+=TickFrame;
        Shown+=delegate{lastTick=watch.Elapsed.TotalSeconds;timer.Start();};
        FormClosing+=delegate{if(!VerifyMode)Preferences.Save(Location);};
    }
    void InitializeFooter() {
        footer.Controls.Add(status);footer.Controls.Add(hint);footer.Controls.Add(performance);
        foreach(SoftButton b in new SoftButton[]{feed,home,pause,mode,menu})footer.Controls.Add(b);
        status.Font=new Font("Microsoft YaHei UI",12,FontStyle.Regular);status.ForeColor=Color.FromArgb(48,73,53);
        hint.Font=subFont;hint.ForeColor=Color.FromArgb(112,124,105);performance.Font=subFont;performance.ForeColor=Color.FromArgb(125,133,116);
        feed.Primary=true;
        feed.Click+=delegate {ToggleFeeding();};
        home.Click+=delegate {RunInteraction(Mood.Basking);};
        pause.Click+=delegate {TogglePause();};mode.Click+=delegate {ToggleDesktop();};menu.Click+=delegate {ShowSettings();};
    }
    void InitializeEvents() {
        Resize+=delegate {if(WindowState!=FormWindowState.Minimized)ArrangeControls();};
        KeyDown+=delegate(object sender,KeyEventArgs e) {
            if(e.KeyCode==Keys.Space)TogglePause();
            if(e.KeyCode==Keys.Escape&&Preferences.Compact)ToggleDesktop();
            if(e.KeyCode==Keys.F)feed.PerformClickCompat();
        };
        Scene.StateChanged+=RefreshLabels;
        Scene.ContextRequested+=delegate(Point p) {ShowContext(Scene,p);};
    }
    void InitializeTray() {
        tray.Text="龟仔 · 桌面草龟";tray.Icon=Icon;tray.Visible=true;
        ContextMenuStrip strip=new ContextMenuStrip();
        strip.Items.Add("显示龟仔",null,delegate {Show();WindowState=FormWindowState.Normal;Activate();});
        strip.Items.Add("桌面 / 观景窗口",null,delegate {ToggleDesktop();Show();});
        strip.Items.Add("退出",null,delegate {Close();});tray.ContextMenuStrip=strip;
        tray.DoubleClick+=delegate {Show();WindowState=FormWindowState.Normal;Activate();};
    }
    internal void ToggleDesktop() {
        if(Preferences.Compact)desktopLocation=Location;else gardenLocation=Location;
        Preferences.Compact=!Preferences.Compact;ApplyLayout();
    }
    internal void ApplyLayout() {
        Rectangle work=Screen.FromPoint(Preferences.Compact?desktopLocation:gardenLocation).WorkingArea;
        SuspendLayout();
        if(Preferences.Compact) {
            int width=(int)Geo.Clamp(Preferences.DesktopWidth,280,Math.Max(280,Math.Min(work.Width-20,(work.Height-20)/.86)));
            ClientSize=new Size(width,(int)(width*.86));BackColor=Color.Magenta;TransparencyKey=Color.Magenta;
            Location=Settings.Fit(desktopLocation,Size,work);TopMost=Preferences.Topmost;
        } else {
            TransparencyKey=Color.Empty;BackColor=Color.FromArgb(242,241,231);
            ClientSize=new Size(Math.Min(960,work.Width-30),Math.Min(760,work.Height-30));
            Location=Settings.Fit(gardenLocation,Size,work);TopMost=false;
        }
        Scene.Desktop=Preferences.Compact;header.BackColor=footer.BackColor=BackColor;
        ArrangeControls();ResumeLayout();Invalidate(true);Scene.Render();
    }
    void ArrangeControls() {
        bool compact=Preferences.Compact;
        header.SetBounds(compact?12:0,compact?3:0,Width-(compact?24:0),compact?36:114);
        int footHeight=compact?53:160;
        footer.SetBounds(compact?12:0,Height-footHeight-(compact?5:0),Width-(compact?24:0),footHeight);
        Scene.SetBounds(0,compact?40:114,Width,Math.Max(80,Height-(compact?100:274)));
        close.SetBounds(header.Width-42,compact?1:20,30,28);minimize.SetBounds(header.Width-78,compact?1:20,30,28);
        status.Visible=hint.Visible=performance.Visible=!compact;home.Visible=!compact;
        status.SetBounds(40,4,Width-80,28);hint.SetBounds(40,36,Width-80,25);
        performance.SetBounds(40,125,Width-80,22);
        int buttonWidth=compact?(footer.Width-24)/4:110,x=compact?0:40,y=compact?5:75;
        foreach(SoftButton b in new SoftButton[]{feed,home,pause,mode,menu}) {
            if(compact&&b==home)continue;b.SetBounds(x,y,buttonWidth,compact?34:40);x+=buttonWidth+(compact?8:12);
        }
        mode.Text=compact?"观景窗":"桌面陪伴";header.Invalidate();RefreshLabels();
    }
    void PaintHeader(object sender,PaintEventArgs e) {
        bool compact=Preferences.Compact;
        if(compact) {
            using(SolidBrush bg=new SolidBrush(Color.FromArgb(242,241,231)))e.Graphics.FillRectangle(bg,0,0,header.Width,34);
            TextRenderer.DrawText(e.Graphics,"龟仔  ·  拖动这里移动",subFont,new Point(12,9),Color.FromArgb(56,82,61));return;
        }
        TextRenderer.DrawText(e.Graphics,"龟仔",titleFont,new Point(36,14),Color.FromArgb(43,70,51));
        TextRenderer.DrawText(e.Graphics,"一方水石，一只小龟。",subFont,new Point(40,75),Color.FromArgb(121,130,110));
        TextRenderer.DrawText(e.Graphics,"慢一点，它就会靠近你",subFont,new Point(Width-235,80),Color.FromArgb(121,130,110));
        using(Pen line=new Pen(Color.FromArgb(216,220,203)))e.Graphics.DrawLine(line,40,109,Width-40,109);
    }
    void TickFrame(object sender,EventArgs e) {
        double now=watch.Elapsed.TotalSeconds,dt=now-lastTick;lastTick=now;
        if(WindowState==FormWindowState.Minimized||!Visible) {timer.Interval=500;return;}
        Scene.Brain.Tick(dt);Scene.Render();timer.Interval=1000/Scene.Brain.TargetFps;
        if(Preferences.Compact) {
            Point mouse=PointToClient(Cursor.Position);
            bool show=ClientRectangle.Contains(mouse);
            header.Visible=footer.Visible=show;
        } else header.Visible=footer.Visible=true;
        if(now-lastMetrics>1) {UpdateMetrics();lastMetrics=now;RefreshLabels();}
    }
    void UpdateMetrics() {
        using(Process process=Process.GetCurrentProcess()) {
            process.Refresh();performance.Text=Scene.Brain.TargetFps+" FPS   ·   内存 "+(process.PrivateMemorySize64/1048576.0).ToString("F0")+" MB";
            if(Scene is OpenGlSceneView)performance.Text+="   ·   中键拖动旋转，滚轮缩放";
        }
    }
    void RefreshLabels() {
        string text=Scene.Brain.Paused?"暂停了，等你回来":Scene.Brain.Status;
        if(text!=lastStatus){status.Text="●  "+text;lastStatus=text;}
        hint.Text=Scene.Brain.Feeding?"在石头旁的水面点击，投下一颗龟粮。最多同时漂浮 8 颗。":"鼠标突然靠近会缩头；安静停留一会儿，它会探头、追着试咬。";
        feed.Invalidate();pause.Invalidate();
    }
    void TogglePause() {Scene.Brain.Paused=!Scene.Brain.Paused;pause.Text=Scene.Brain.Paused?"继续":"暂停";RefreshLabels();}
    void DragWindow(object sender,MouseEventArgs e) {if(e.Button==MouseButtons.Left){Native.ReleaseCapture();Native.SendMessage(Handle,0xA1,2,0);}}
    void ShowSettings() {
        ContextMenuStrip strip=new ContextMenuStrip();
        AddSettings(strip.Items);strip.Closed+=delegate {strip.Dispose();};
        strip.Show(menu,new Point(0,0));
    }
    void AddSettings(ToolStripItemCollection items) {
        items.Add(Scene.Brain.Paused?"继续活动":"暂停活动",null,delegate {TogglePause();});
        items.Add(Preferences.Compact?"打开观景窗口":"切换透明桌面",null,delegate {ToggleDesktop();});
        items.Add(new ToolStripSeparator());
        items.Add("大小：小",null,delegate {SetSize(340);});items.Add("大小：中",null,delegate {SetSize(460);});
        items.Add("大小：大",null,delegate {SetSize(600);});items.Add("自定义大小…",null,delegate {AdjustSize();});
        items.Add(new ToolStripSeparator());
        ToolStripMenuItem low=new ToolStripMenuItem("省电模式（闲置 20 帧）");low.Checked=Preferences.LowPower;
        low.Click+=delegate {Preferences.LowPower=!Preferences.LowPower;Scene.Brain.LowPower=Preferences.LowPower;};items.Add(low);
        ToolStripMenuItem top=new ToolStripMenuItem("桌面模式置顶");top.Checked=Preferences.Topmost;
        top.Click+=delegate {Preferences.Topmost=!Preferences.Topmost;TopMost=Preferences.Compact&&Preferences.Topmost;};items.Add(top);
        items.Add("最小化",null,delegate {WindowState=FormWindowState.Minimized;});
    }
    void ShowContext(Control anchor,Point point) {
        ContextMenuStrip strip=new ContextMenuStrip();
        strip.Items.Add(Scene.Brain.Feeding?"结束投喂":"投喂龟粮",null,delegate {ToggleFeeding();});
        strip.Items.Add("轻敲龟壳",null,delegate {RunInteraction(Mood.Hidden);});
        strip.Items.Add("去石头晒背",null,delegate {RunInteraction(Mood.Basking);});
        strip.Items.Add("下水闲逛",null,delegate {RunInteraction(Mood.Swimming);});
        strip.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem settings=new ToolStripMenuItem("设置");AddSettings(settings.DropDownItems);strip.Items.Add(settings);
        strip.Items.Add("退出",null,delegate {Close();});
        strip.Closed+=delegate {strip.Dispose();};strip.Show(anchor,point);
    }
    void ToggleFeeding() {
        if(!Scene.Brain.Feeding)Scene.Brain.Paused=false;
        Scene.Brain.Feeding=!Scene.Brain.Feeding;SyncInteractionControls();
    }
    void RunInteraction(Mood mood) {
        Scene.Brain.RequestActivity(mood);SyncInteractionControls();
    }
    void SyncInteractionControls() {
        feed.Active=Scene.Brain.Feeding;feed.Text=Scene.Brain.Feeding?"结束投喂":"投喂";
        pause.Text=Scene.Brain.Paused?"继续":"暂停";RefreshLabels();
    }
    void SetSize(int width) {
        Preferences.DesktopWidth=width;
        if(!Preferences.Compact)ToggleDesktop();else {desktopLocation=Location;ApplyLayout();}
    }
    void AdjustSize() {
        int original=Preferences.DesktopWidth;
        if(!Preferences.Compact)ToggleDesktop();
        using(SizeDialog dialog=new SizeDialog(original,Screen.FromControl(this).WorkingArea.Width-24)) {
            dialog.SizePreview+=delegate(int w) {SetSize(w);};
            if(dialog.ShowDialog(this)==DialogResult.OK)SetSize(dialog.SelectedWidth);else SetSize(original);
        }
    }
    protected override void Dispose(bool disposing) {
        if(disposing){timer.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();titleFont.Dispose();subFont.Dispose();status.Font.Dispose();}
        base.Dispose(disposing);
    }
}
internal static class ButtonExtensions {
    internal static void PerformClickCompat(this Control button) {
        Native.SendMessage(button.Handle,0x201,1,0);Native.SendMessage(button.Handle,0x202,0,0);
    }
}
}
