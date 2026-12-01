using System;

namespace TurtleIsle {
internal static class Shell {
    internal static Mesh Create() {
        Mesh mesh=new Mesh();
        const int rings=36,slices=100;
        for(int j=0;j<rings;j++) for(int i=0;i<slices;i++) {
            double r0=(double)j/rings,r1=(double)(j+1)/rings;
            double a0=i*2*Math.PI/slices,a1=(i+1)*2*Math.PI/slices;
            mesh.Quad(Surface(r0,a0),Surface(r1,a0),Surface(r1,a1),Surface(r0,a1));
        }
        for(int i=0;i<slices;i++) {
            double a=i*2*Math.PI/slices,b=(i+1)*2*Math.PI/slices;
            Vertex p=Surface(1,a),q=Surface(1,b);
            mesh.Quad(p,q,new Vertex(new V3(q.P.X,.155,q.P.Z),q.N,new Tint(.22,.18,.12)),
                new Vertex(new V3(p.P.X,.155,p.P.Z),p.N,new Tint(.22,.18,.12)));
        }
        return mesh;
    }
    static Vertex Surface(double r,double a) {
        double u=r*Math.Cos(a),v=r*Math.Sin(a);
        V3 p=Point(u,v),du=Point(u+.001,v)-Point(u-.001,v),dv=Point(u,v+.001)-Point(u,v-.001);
        V3 n=V3.Cross(dv,du).Unit;
        return new Vertex(p,n,ScuteColor(u,v));
    }
    static V3 Point(double u,double v) {
        double r=Math.Sqrt(u*u+v*v),d=Math.Max(0,1-r*r);
        double keel=(Math.Exp(-u*u*150)*.032+Math.Exp(-Math.Pow(u-.5,2)*170)*.022+
            Math.Exp(-Math.Pow(u+.5,2)*170)*.022)*Math.Max(0,1-v*v);
        double y=.22+.56*Math.Pow(d,.66)+keel;
        return new V3(u*.75,y,v*1.09);
    }
    static Tint ScuteColor(double u,double v) {
        double radius=Math.Sqrt(u*u+v*v),near=100,second=100,cx=0,cz=0;
        int index=0,best=0;
        for(int row=0;row<5;row++) Test(u,v,0,-.77+row*.385,ref near,ref second,ref cx,ref cz,ref best,index++);
        for(int side=-1;side<=1;side+=2) for(int row=0;row<4;row++)
            Test(u,v,side*.55,-.63+row*.42,ref near,ref second,ref cx,ref cz,ref best,index++);
        if(radius>.83) {
            double angle=Math.Atan2(v,u),f=(angle+Math.PI)*11/Math.PI;
            double boundary=Math.Min(f-Math.Floor(f),Math.Ceiling(f)-f);
            return new Tint(.27,.245,.175).Shade(boundary<.055?.55:1+.13*Math.Sin(radius*120));
        }
        double edge=second-near,local=Math.Sqrt(Math.Pow((u-cx)*1.25,2)+Math.Pow(v-cz,2));
        double rings=Math.Pow(.5+.5*Math.Cos(local*110),10)*.12;
        double age=.94+.09*Math.Sin(best*2.31)+Geo.Noise(u*2,0,v*2)*.10;
        Tint baseColor=Tint.Mix(new Tint(.24,.218,.16),new Tint(.37,.32,.22),Geo.Clamp(local*2,0,1));
        if(edge<.013) return new Tint(.105,.105,.077);
        if(edge<.026) return new Tint(.43,.385,.27).Shade(.85);
        return baseColor.Shade(age+rings);
    }
    static void Test(double u,double v,double x,double z,ref double nearest,ref double second,
        ref double cx,ref double cz,ref int best,int index) {
        double d=Math.Pow((u-x)*.84,2)+Math.Pow(v-z,2);
        if(d<nearest) { second=nearest;nearest=d;cx=x;cz=z;best=index; }
        else if(d<second) second=d;
    }
}
}
