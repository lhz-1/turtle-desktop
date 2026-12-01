using System;
using System.Runtime.InteropServices;

namespace TurtleIsle {
internal static class GL {
    internal const uint COLOR=0x4000, DEPTH=0x100, TRIANGLES=4, LINES=1, LINE_STRIP=3;
    internal const uint DEPTH_TEST=0xB71, LIGHTING=0xB50, LIGHT0=0x4000, LIGHT1=0x4001;
    internal const uint BLEND=0xBE2, SRC_ALPHA=0x302, ONE_MINUS_SRC_ALPHA=0x303;
    internal const uint MODELVIEW=0x1700, PROJECTION=0x1701, COLOR_MATERIAL=0xB57;
    internal const uint NORMALIZE=0xBA1, COMPILE=0x1300, AMBIENT=0x1200, DIFFUSE=0x1201;
    internal const uint POSITION=0x1203, FRONT_AND_BACK=0x408, AMBIENT_AND_DIFFUSE=0x1602;
    internal const uint SPECULAR=0x1202, SHININESS=0x1601, SMOOTH=0x1D01;
    [DllImport("opengl32.dll")] internal static extern void glClearColor(float r,float g,float b,float a);
    [DllImport("opengl32.dll")] internal static extern void glClear(uint bits);
    [DllImport("opengl32.dll")] internal static extern void glEnable(uint cap);
    [DllImport("opengl32.dll")] internal static extern void glDisable(uint cap);
    [DllImport("opengl32.dll")] internal static extern void glViewport(int x,int y,int w,int h);
    [DllImport("opengl32.dll")] internal static extern void glMatrixMode(uint mode);
    [DllImport("opengl32.dll")] internal static extern void glLoadIdentity();
    [DllImport("opengl32.dll")] internal static extern void glOrtho(double l,double r,double b,double t,double n,double f);
    [DllImport("opengl32.dll")] internal static extern void glMultMatrixd(double[] m);
    [DllImport("opengl32.dll")] internal static extern void glPushMatrix();
    [DllImport("opengl32.dll")] internal static extern void glPopMatrix();
    [DllImport("opengl32.dll")] internal static extern void glTranslated(double x,double y,double z);
    [DllImport("opengl32.dll")] internal static extern void glRotated(double angle,double x,double y,double z);
    [DllImport("opengl32.dll")] internal static extern void glScaled(double x,double y,double z);
    [DllImport("opengl32.dll")] internal static extern void glBegin(uint kind);
    [DllImport("opengl32.dll")] internal static extern void glEnd();
    [DllImport("opengl32.dll")] internal static extern void glVertex3d(double x,double y,double z);
    [DllImport("opengl32.dll")] internal static extern void glNormal3d(double x,double y,double z);
    [DllImport("opengl32.dll")] internal static extern void glColor4f(float r,float g,float b,float a);
    [DllImport("opengl32.dll")] internal static extern void glLightfv(uint light,uint pname,float[] values);
    [DllImport("opengl32.dll")] internal static extern void glMaterialf(uint face,uint pname,float value);
    [DllImport("opengl32.dll")] internal static extern void glMaterialfv(uint face,uint pname,float[] values);
    [DllImport("opengl32.dll")] internal static extern void glColorMaterial(uint face,uint mode);
    [DllImport("opengl32.dll")] internal static extern void glBlendFunc(uint src,uint dst);
    [DllImport("opengl32.dll")] internal static extern void glDepthMask(byte enabled);
    [DllImport("opengl32.dll")] internal static extern void glLineWidth(float width);
    [DllImport("opengl32.dll")] internal static extern void glShadeModel(uint mode);
    [DllImport("opengl32.dll")] internal static extern uint glGenLists(int count);
    [DllImport("opengl32.dll")] internal static extern void glNewList(uint id,uint mode);
    [DllImport("opengl32.dll")] internal static extern void glEndList();
    [DllImport("opengl32.dll")] internal static extern void glCallList(uint id);
    [DllImport("opengl32.dll")] internal static extern void glDeleteLists(uint id,int count);
    [DllImport("opengl32.dll")] internal static extern void glReadPixels(int x,int y,int w,int h,uint format,uint type,IntPtr pixels);
    [DllImport("opengl32.dll")] internal static extern void glReadBuffer(uint mode);
    [DllImport("opengl32.dll")] internal static extern void glPixelStorei(uint pname,int value);
    [DllImport("opengl32.dll")] internal static extern void glGenTextures(int n,out uint texture);
    [DllImport("opengl32.dll")] internal static extern void glDeleteTextures(int n,ref uint texture);
    [DllImport("opengl32.dll")] internal static extern void glBindTexture(uint target,uint texture);
    [DllImport("opengl32.dll")] internal static extern void glTexParameteri(uint target,uint pname,int value);
    [DllImport("opengl32.dll")] internal static extern void glTexImage2D(uint target,int level,int internalFormat,int width,int height,int border,uint format,uint type,IntPtr pixels);
    [DllImport("opengl32.dll")] internal static extern void glTexEnvi(uint target,uint pname,int value);
    [DllImport("opengl32.dll")] internal static extern void glEnableClientState(uint state);
    [DllImport("opengl32.dll")] internal static extern void glDisableClientState(uint state);
    [DllImport("opengl32.dll")] internal static extern void glVertexPointer(int size,uint type,int stride,IntPtr data);
    [DllImport("opengl32.dll")] internal static extern void glNormalPointer(uint type,int stride,IntPtr data);
    [DllImport("opengl32.dll")] internal static extern void glTexCoordPointer(int size,uint type,int stride,IntPtr data);
    [DllImport("opengl32.dll")] internal static extern void glDrawElements(uint mode,int count,uint type,IntPtr data);
    [DllImport("opengl32.dll")] internal static extern uint glGetError();
    [DllImport("opengl32.dll")] internal static extern IntPtr glGetString(uint name);
    [DllImport("opengl32.dll")] internal static extern IntPtr wglCreateContext(IntPtr dc);
    [DllImport("opengl32.dll")] internal static extern bool wglMakeCurrent(IntPtr dc,IntPtr rc);
    [DllImport("opengl32.dll")] internal static extern bool wglDeleteContext(IntPtr rc);
    [DllImport("opengl32.dll")] internal static extern IntPtr wglGetProcAddress(string name);
}

internal static class Native {
    [StructLayout(LayoutKind.Sequential)] internal struct PixelFormat {
        internal ushort Size,Version;
        internal uint Flags;
        internal byte PixelType,ColorBits,RedBits,RedShift,GreenBits,GreenShift,BlueBits,BlueShift;
        internal byte AlphaBits,AlphaShift,AccumBits,AccumRedBits,AccumGreenBits,AccumBlueBits,AccumAlphaBits;
        internal byte DepthBits,StencilBits,AuxBuffers,LayerType,Reserved;
        internal uint LayerMask,VisibleMask,DamageMask;
    }
    [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr window,IntPtr dc);
    [DllImport("gdi32.dll")] internal static extern int ChoosePixelFormat(IntPtr dc,ref PixelFormat format);
    [DllImport("gdi32.dll")] internal static extern bool SetPixelFormat(IntPtr dc,int index,ref PixelFormat format);
    [DllImport("gdi32.dll")] internal static extern bool SwapBuffers(IntPtr dc);
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
    [DllImport("user32.dll")] internal static extern IntPtr SendMessage(IntPtr hwnd,int msg,int wParam,int lParam);
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr hwnd);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] internal delegate bool SwapInterval(int interval);
}
}
