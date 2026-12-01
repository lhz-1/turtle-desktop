using System;
using System.Collections.Generic;

namespace TurtleIsle {
internal struct V3 {
    internal double X,Y,Z;
    internal V3(double x,double y,double z) { X=x; Y=y; Z=z; }
    public static V3 operator +(V3 a,V3 b) { return new V3(a.X+b.X,a.Y+b.Y,a.Z+b.Z); }
    public static V3 operator -(V3 a,V3 b) { return new V3(a.X-b.X,a.Y-b.Y,a.Z-b.Z); }
    public static V3 operator *(V3 a,double s) { return new V3(a.X*s,a.Y*s,a.Z*s); }
    internal double Length { get { return Math.Sqrt(X*X+Y*Y+Z*Z); } }
    internal V3 Unit { get { return this*(1/Math.Max(.000001,Length)); } }
    internal static double Dot(V3 a,V3 b) { return a.X*b.X+a.Y*b.Y+a.Z*b.Z; }
    internal static V3 Cross(V3 a,V3 b) { return new V3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X); }
}
internal struct Tint {
    internal float R,G,B,A;
    internal Tint(double r,double g,double b) : this(r,g,b,1) {}
    internal Tint(double r,double g,double b,double a) { R=(float)r;G=(float)g;B=(float)b;A=(float)a; }
    internal Tint Shade(double s) { return new Tint(Math.Min(1,R*s),Math.Min(1,G*s),Math.Min(1,B*s),A); }
    internal void Apply() { GL.glColor4f(R,G,B,A); }
    internal static Tint Mix(Tint a,Tint b,double t) { return new Tint(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t,a.A+(b.A-a.A)*t); }
}
internal struct Vertex {
    internal V3 P,N; internal Tint C;
    internal Vertex(V3 p,V3 n,Tint c) { P=p; N=n; C=c; }
    internal void Emit() { C.Apply(); GL.glNormal3d(N.X,N.Y,N.Z); GL.glVertex3d(P.X,P.Y,P.Z); }
}
internal sealed class Mesh : IDisposable {
    internal List<Vertex> Vertices=new List<Vertex>();
    uint list;
    internal int Triangles { get { return Vertices.Count/3; } }
    internal void Tri(Vertex a,Vertex b,Vertex c) { Vertices.Add(a);Vertices.Add(b);Vertices.Add(c); }
    internal void Flat(V3 a,V3 b,V3 c,Tint color) {
        V3 n=V3.Cross(b-a,c-a).Unit;
        Tri(new Vertex(a,n,color),new Vertex(b,n,color),new Vertex(c,n,color));
    }
    internal void Quad(Vertex a,Vertex b,Vertex c,Vertex d) { Tri(a,b,c);Tri(a,c,d); }
    internal void Bake() {
        list=GL.glGenLists(1); GL.glNewList(list,GL.COMPILE); GL.glBegin(GL.TRIANGLES);
        foreach(Vertex v in Vertices) v.Emit();
        GL.glEnd(); GL.glEndList();
    }
    internal void Draw() { GL.glCallList(list); }
    public void Dispose() { if(list!=0) GL.glDeleteLists(list,1); list=0; }
}
internal static class Geo {
    internal const double PI=Math.PI;
    internal static double Clamp(double v,double min,double max) { return Math.Max(min,Math.Min(max,v)); }
    internal static double Smooth(double a,double b,double x) {
        double t=Clamp((x-a)/(b-a),0,1); return t*t*(3-2*t);
    }
    internal static double Noise(double x,double y,double z) {
        return .52*Math.Sin(x*7.13+z*3.31+y)*Math.Sin(z*9.1-x*2.7)+.23*Math.Sin(x*29.3+y*16.7+z*21.8);
    }
    internal static Mesh Ellipsoid(V3 center,V3 radius,Tint color,int slices,int rings) {
        Mesh mesh=new Mesh();
        for(int j=0;j<rings;j++) for(int i=0;i<slices;i++) {
            double a=2*PI*i/slices,b=2*PI*(i+1)/slices,c=PI*j/rings,d=PI*(j+1)/rings;
            mesh.Quad(EllVertex(center,radius,a,c,color),EllVertex(center,radius,b,c,color),
                EllVertex(center,radius,b,d,color),EllVertex(center,radius,a,d,color));
        }
        return mesh;
    }
    static Vertex EllVertex(V3 c,V3 r,double a,double b,Tint color) {
        V3 u=new V3(Math.Sin(b)*Math.Cos(a),Math.Cos(b),Math.Sin(b)*Math.Sin(a));
        V3 p=new V3(c.X+r.X*u.X,c.Y+r.Y*u.Y,c.Z+r.Z*u.Z);
        V3 n=new V3(u.X/r.X,u.Y/r.Y,u.Z/r.Z).Unit;
        return new Vertex(p,n,color.Shade(1+Noise(p.X,p.Y,p.Z)*.10));
    }
    internal static void Add(Mesh dst,Mesh src) { dst.Vertices.AddRange(src.Vertices); }
    internal static void Tube(Mesh mesh,V3 a,V3 b,double ra,double rb,Tint color,int sides) {
        V3 axis=(b-a).Unit,refAxis=Math.Abs(axis.Y)>.9?new V3(1,0,0):new V3(0,1,0);
        V3 u=V3.Cross(axis,refAxis).Unit,v=V3.Cross(axis,u).Unit;
        for(int i=0;i<sides;i++) {
            double p=2*PI*i/sides,q=2*PI*(i+1)/sides;
            V3 n=u*Math.Cos(p)+v*Math.Sin(p),m=u*Math.Cos(q)+v*Math.Sin(q);
            mesh.Quad(new Vertex(a+n*ra,n,color),new Vertex(a+m*ra,m,color),
                new Vertex(b+m*rb,m,color),new Vertex(b+n*rb,n,color));
        }
    }
    internal static void Disk(double x,double y,double z,double rx,double rz,Tint color,int count) {
        GL.glBegin(GL.TRIANGLES);
        for(int i=0;i<count;i++) {
            double a=2*PI*i/count,b=2*PI*(i+1)/count;
            color.Apply(); GL.glNormal3d(0,1,0);GL.glVertex3d(x,y,z);
            GL.glVertex3d(x+rx*Math.Cos(a),y,z+rz*Math.Sin(a));
            GL.glVertex3d(x+rx*Math.Cos(b),y,z+rz*Math.Sin(b));
        }
        GL.glEnd();
    }
    internal static void Ring(double x,double y,double z,double radius,Tint color) {
        color.Apply();GL.glBegin(GL.LINE_STRIP);
        for(int i=0;i<=56;i++) { double a=i*PI/28;GL.glVertex3d(x+Math.Cos(a)*radius,y,z+Math.Sin(a)*radius); }
        GL.glEnd();
    }
}
}
