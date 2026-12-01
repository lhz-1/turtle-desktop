using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TurtleIsle {
internal sealed class SceneView : Control {
    IntPtr dc,context;
    internal Habitat Habitat;
    internal ScanModel Turtle;
    internal readonly Brain Brain=new Brain();
    internal bool Desktop;
    internal bool RenderHabitat=true;
    internal double Yaw=.32,Elevation=.79,Zoom=2.42;
    internal string RendererName="";
    internal event Action StateChanged;
    internal event Action<Point> ContextRequested;
    V3 eye,right,up,forward,focus=new V3(0,.08,0);
    Point previous;
    DateTime lastPointer=DateTime.UtcNow;
    bool rotating;
    internal SceneView() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
        BackColor=Color.FromArgb(242,241,231);TabStop=true;
    }
    protected override CreateParams CreateParams {
        get {CreateParams p=base.CreateParams;p.ClassStyle|=0x20;return p;}
    }
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);InitializeGL();
    }
    void InitializeGL() {
        dc=Native.GetDC(Handle);
        Native.PixelFormat p=new Native.PixelFormat();p.Size=(ushort)Marshal.SizeOf(p);p.Version=1;
        p.Flags=0x4|0x20|0x1;p.PixelType=0;p.ColorBits=32;p.AlphaBits=8;p.DepthBits=24;
        int index=Native.ChoosePixelFormat(dc,ref p);
        if(index==0||!Native.SetPixelFormat(dc,index,ref p))throw new InvalidOperationException("无法初始化 OpenGL 像素格式。");
        context=GL.wglCreateContext(dc);
        if(context==IntPtr.Zero||!GL.wglMakeCurrent(dc,context))throw new InvalidOperationException("无法创建 OpenGL 上下文。");
        RendererName=Marshal.PtrToStringAnsi(GL.glGetString(0x1F01));
        Gpu.Initialize();
        IntPtr interval=GL.wglGetProcAddress("wglSwapIntervalEXT");
        if(interval!=IntPtr.Zero) ((Native.SwapInterval)Marshal.GetDelegateForFunctionPointer(interval,typeof(Native.SwapInterval)))(0);
        GL.glEnable(GL.DEPTH_TEST);GL.glEnable(GL.NORMALIZE);GL.glShadeModel(GL.SMOOTH);
        GL.glEnable(GL.COLOR_MATERIAL);GL.glColorMaterial(GL.FRONT_AND_BACK,GL.AMBIENT_AND_DIFFUSE);
        GL.glEnable(GL.LIGHTING);GL.glEnable(GL.LIGHT0);GL.glEnable(GL.LIGHT1);
        GL.glLightfv(GL.LIGHT0,GL.AMBIENT,new float[]{.30f,.32f,.27f,1});
        GL.glLightfv(GL.LIGHT0,GL.DIFFUSE,new float[]{.94f,.90f,.76f,1});
        GL.glLightfv(GL.LIGHT1,GL.DIFFUSE,new float[]{.24f,.31f,.29f,1});
        Habitat=new Habitat();Turtle=new ScanModel();
    }
    protected override void OnPaintBackground(PaintEventArgs e) {}
    protected override void OnPaint(PaintEventArgs e) {Render();}
    internal void Render() {
        if(context==IntPtr.Zero||Width<1||Height<1)return;
        GL.wglMakeCurrent(dc,context);
        if(Desktop)GL.glClearColor(1,0,1,1);else GL.glClearColor(242/255f,241/255f,231/255f,1);
        GL.glClear(GL.COLOR|GL.DEPTH);SetCamera();
        GL.glLightfv(GL.LIGHT0,GL.POSITION,new float[]{-3,7,5,0});
        GL.glLightfv(GL.LIGHT1,GL.POSITION,new float[]{4,3,-5,0});
        if(RenderHabitat){DrawShadow();Habitat.DrawSolid();DrawTurtleShadow();}
        Turtle.Draw(Brain,Brain.Time);
        if(RenderHabitat)Habitat.DrawWater(Brain,Brain.Time);
        Native.SwapBuffers(dc);
    }
    void SetCamera() {
        double aspect=(double)Width/Height;
        eye=focus+new V3(Math.Sin(Yaw)*Math.Cos(Elevation),Math.Sin(Elevation),Math.Cos(Yaw)*Math.Cos(Elevation))*10;
        forward=(focus-eye).Unit;right=V3.Cross(forward,new V3(0,1,0)).Unit;up=V3.Cross(right,forward).Unit;
        GL.glViewport(0,0,Width,Height);GL.glMatrixMode(GL.PROJECTION);GL.glLoadIdentity();
        GL.glOrtho(-Zoom*aspect,Zoom*aspect,-Zoom,Zoom,.1,40);
        GL.glMatrixMode(GL.MODELVIEW);GL.glLoadIdentity();
        GL.glMultMatrixd(new double[]{right.X,up.X,-forward.X,0,right.Y,up.Y,-forward.Y,0,
            right.Z,up.Z,-forward.Z,0,0,0,0,1});GL.glTranslated(-eye.X,-eye.Y,-eye.Z);
    }
    void DrawShadow() {
        if(Desktop)return;
        GL.glDisable(GL.LIGHTING);GL.glEnable(GL.BLEND);GL.glBlendFunc(GL.SRC_ALPHA,GL.ONE_MINUS_SRC_ALPHA);GL.glDepthMask(0);
        for(int i=10;i>0;i--) Geo.Disk(.05,-.49,.12,3.0+i*.038,2.05+i*.025,new Tint(.20,.30,.22,.012),80);
        GL.glDepthMask(1);GL.glDisable(GL.BLEND);GL.glEnable(GL.LIGHTING);
    }
    void DrawTurtleShadow() {
        GL.glDisable(GL.LIGHTING);GL.glEnable(GL.BLEND);GL.glBlendFunc(GL.SRC_ALPHA,GL.ONE_MINUS_SRC_ALPHA);
        Geo.Disk(Brain.Position.X,Brain.Ground+.007,Brain.Position.Z,.48,.66,new Tint(.06,.10,.06,.25),40);
        GL.glDisable(GL.BLEND);GL.glEnable(GL.LIGHTING);
    }
    internal V3 ToWorld(Point point) {
        double sx=(point.X/(double)Math.Max(1,Width)*2-1)*Zoom*Width/Math.Max(1,Height);
        double sy=(1-point.Y/(double)Math.Max(1,Height)*2)*Zoom;
        V3 origin=eye+right*sx+up*sy;
        return origin+forward*((.07-origin.Y)/forward.Y);
    }
    internal Point ToScreen(V3 p) {
        V3 d=p-focus;double aspect=(double)Width/Height;
        return new Point((int)((V3.Dot(d,right)/(Zoom*aspect)+1)*Width/2),
            (int)((1-V3.Dot(d,up)/Zoom)*Height/2));
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if(rotating) {
            Yaw+=(e.X-previous.X)*.008;Elevation=Geo.Clamp(Elevation+(e.Y-previous.Y)*.004,.40,1.2);
            Render();
        } else {
            V3 p=ToWorld(e.Location),last=ToWorld(previous);
            double dt=Math.Max(.016,(DateTime.UtcNow-lastPointer).TotalSeconds);
            Brain.PointerAt(p,TurtleIsle.Habitat.InPool(p),(p-last).Length/dt);
            Cursor=Brain.Feeding?Cursors.Cross:Cursors.Default;
        }
        previous=e.Location;lastPointer=DateTime.UtcNow;
    }
    protected override void OnMouseLeave(EventArgs e) {
        base.OnMouseLeave(e);if(!rotating)Brain.PointerAt(Brain.Pointer,false,0);
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);Focus();
        if(e.Button==MouseButtons.Middle){rotating=true;previous=e.Location;Capture=true;return;}
        if(e.Button!=MouseButtons.Left)return;
        V3 p=ToWorld(e.Location);
        if(Brain.Feeding)Brain.Feed(p);
        else if((p-Brain.Position).Length<.9)Brain.Startle();
        if(StateChanged!=null)StateChanged();
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);rotating=false;Capture=false;
        if(e.Button==MouseButtons.Right&&ContextRequested!=null)ContextRequested(e.Location);
    }
    protected override void OnMouseWheel(MouseEventArgs e) {
        base.OnMouseWheel(e);Zoom=Geo.Clamp(Zoom-e.Delta*.0015,1.8,3.5);Render();
    }
    internal void CapturePng(string file) {
        Render();GL.glReadBuffer(0x404);GL.glPixelStorei(0xD05,4);
        using(Bitmap bitmap=new Bitmap(Width,Height,PixelFormat.Format24bppRgb)) {
            BitmapData data=bitmap.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format24bppRgb);
            GL.glReadPixels(0,0,Width,Height,0x80E0,0x1401,data.Scan0);bitmap.UnlockBits(data);
            bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);bitmap.Save(file,ImageFormat.Png);
        }
    }
    protected override void OnHandleDestroyed(EventArgs e) {
        if(context!=IntPtr.Zero) {
            GL.wglMakeCurrent(dc,context);
            if(Turtle!=null)Turtle.Dispose();if(Habitat!=null)Habitat.Dispose();
            GL.wglMakeCurrent(IntPtr.Zero,IntPtr.Zero);GL.wglDeleteContext(context);
            Native.ReleaseDC(Handle,dc);context=IntPtr.Zero;
        }
        base.OnHandleDestroyed(e);
    }
}
}
