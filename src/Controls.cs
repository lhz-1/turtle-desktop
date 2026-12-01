using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TurtleIsle {
internal sealed class SoftButton : Control {
    internal bool Active;
    internal bool Primary;
    bool hovered,pressed;
    readonly Font labelFont=new Font("Microsoft YaHei UI",9f,FontStyle.Regular);
    internal SoftButton(string text) {
        Text=text;Size=new Size(112,40);Cursor=Cursors.Hand;
        SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnPaint(PaintEventArgs e) {
        Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        Color fill=Active||Primary?Color.FromArgb(48,83,66):Color.FromArgb(251,250,245);
        if(hovered)fill=Active||Primary?Color.FromArgb(62,103,80):Color.FromArgb(230,234,221);
        if(pressed)fill=Color.FromArgb(92,121,93);
        using(GraphicsPath path=Round(new Rectangle(0,0,Width-1,Height-1),Height>32?12:9)) {
            using(SolidBrush brush=new SolidBrush(fill))g.FillPath(brush,path);
            using(Pen pen=new Pen(Color.FromArgb(207,214,196)))g.DrawPath(pen,path);
        }
        TextRenderer.DrawText(g,Text,labelFont,ClientRectangle,Active||Primary?Color.White:Color.FromArgb(53,73,56),
            TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
    internal static GraphicsPath Round(Rectangle r,int radius) {
        GraphicsPath p=new GraphicsPath();int d=radius*2;
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;pressed=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)labelFont.Dispose();base.Dispose(disposing);}
}
internal sealed class SizeDialog : Form {
    readonly TrackBar slider=new TrackBar();
    readonly Label value=new Label();
    internal event Action<int> SizePreview;
    internal int SelectedWidth {get{return slider.Value;}}
    internal SizeDialog(int current,int maximum) {
        Text="调整桌面水景大小";FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
        StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(360,170);BackColor=Color.FromArgb(242,241,231);
        Font=new Font("Microsoft YaHei UI",9);
        Label hint=new Label();hint.Text="拖动滑块预览大小，确认后自动记住。";hint.SetBounds(20,18,325,26);Controls.Add(hint);
        slider.Minimum=280;slider.Maximum=Math.Max(280,Math.Min(900,maximum));slider.Value=Math.Min(slider.Maximum,Math.Max(280,current));
        slider.TickFrequency=100;slider.SetBounds(15,52,325,45);Controls.Add(slider);
        value.SetBounds(22,102,170,25);Controls.Add(value);
        Button done=new Button();done.Text="确定";done.DialogResult=DialogResult.OK;done.SetBounds(250,115,85,32);Controls.Add(done);AcceptButton=done;
        slider.ValueChanged+=delegate {UpdateValue();if(SizePreview!=null)SizePreview(slider.Value);};UpdateValue();
    }
    void UpdateValue(){value.Text=slider.Value+" × "+(int)(slider.Value*.86)+" 像素";}
}
}
