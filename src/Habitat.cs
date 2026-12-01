using System;
using System.Collections.Generic;

namespace TurtleIsle {
internal sealed class Habitat : IDisposable {
    Mesh bed,stone,pebbles,plants,foodMesh;
    readonly List<Mesh> meshes=new List<Mesh>();
    readonly uint shader;
    readonly int materialUniform,timeUniform;
    internal int Triangles { get {int n=0;foreach(Mesh m in meshes)n+=m.Triangles;return n;} }
    internal const double PoolRadiusX=3.05,PoolRadiusZ=2.25;
    internal const double RockCenterX=-.62,RockCenterZ=-.40,RockRadiusX=1.58,RockRadiusZ=1.18;
    internal static bool InPool(V3 p,double margin) {return p.X*p.X/(PoolRadiusX*PoolRadiusX*margin*margin)+p.Z*p.Z/(PoolRadiusZ*PoolRadiusZ*margin*margin)<1;}
    internal static bool InPool(V3 p) {return InPool(p,1);}
    internal static double StoneHeight(double x,double z) {
        double r=Math.Sqrt(Math.Pow((x-RockCenterX)/RockRadiusX,2)+Math.Pow((z-RockCenterZ)/RockRadiusZ,2));
        return -.03+.53*(1-Geo.Smooth(.50,1.03,r));
    }
    internal Habitat() {
        shader=Gpu.Program(HabitatShaders.Vertex,HabitatShaders.Fragment);
        materialUniform=Gpu.Uniform(shader,"uMaterial");timeUniform=Gpu.Uniform(shader,"uTime");
        bed=Keep(BuildBed());stone=Keep(BuildStone());pebbles=Keep(BuildPebbles());plants=Keep(BuildPlants());
        foodMesh=Keep(Geo.Ellipsoid(new V3(0,0,0),new V3(.047,.04,.064),new Tint(.46,.255,.10),10,6));
    }
    Mesh Keep(Mesh m) {m.Bake();meshes.Add(m);return m;}
    Mesh BuildBed() {
        Mesh m=new Mesh();const int slices=100;
        Tint sand=new Tint(.67,.66,.49),side=new Tint(.23,.41,.35);
        for(int i=0;i<slices;i++) {
            double a=i*2*Math.PI/slices,b=(i+1)*2*Math.PI/slices;
            V3 p=Outline(a,-.20),q=Outline(b,-.20),lo=Outline(a,-.32),lo2=Outline(b,-.32);
            m.Flat(new V3(0,-.20,0),q,p,sand);
            m.Quad(new Vertex(p,new V3(Math.Cos(a),.15,Math.Sin(a)),side),
                new Vertex(q,new V3(Math.Cos(b),.15,Math.Sin(b)),side),
                new Vertex(lo2,new V3(Math.Cos(b),0,Math.Sin(b)),side.Shade(.65)),
                new Vertex(lo,new V3(Math.Cos(a),0,Math.Sin(a)),side.Shade(.65)));
        }
        return m;
    }
    static V3 Outline(double a,double y) {double r=1+.014*Math.Sin(a*5)+.012*Math.Cos(a*9);return new V3(3.05*r*Math.Cos(a),y,2.25*r*Math.Sin(a));}
    Mesh BuildStone() {
        Mesh m=new Mesh();const int rings=24,slices=88;
        for(int j=0;j<rings;j++)for(int i=0;i<slices;i++) {
            double r=(double)j/rings,s=(double)(j+1)/rings,a=i*2*Math.PI/slices,b=(i+1)*2*Math.PI/slices;
            m.Quad(RockVertex(r,a),RockVertex(s,a),RockVertex(s,b),RockVertex(r,b));
        }
        return m;
    }
    static Vertex RockVertex(double r,double a) {
        double edge=1+.055*Math.Sin(a*5)+.025*Math.Sin(a*11),x=-.62+r*1.65*edge*Math.Cos(a),z=-.4+r*1.24*edge*Math.Sin(a);
        double y=StoneHeight(x,z)-.017+Geo.Noise(x*1.7,0,z*1.7)*.018;
        double dx=(StoneHeight(x+.01,z)-StoneHeight(x-.01,z))/.02;
        double dz=(StoneHeight(x,z+.01)-StoneHeight(x,z-.01))/.02;
        V3 normal=new V3(-dx,1,-dz).Unit;
        double n=Geo.Noise(x*2,y,z*2),moss=Geo.Smooth(.25,.65,Math.Sin(x*6+z*4)*.35+Math.Cos(z*7)*.25);
        Tint color=Tint.Mix(new Tint(.58,.53,.40),new Tint(.30,.38,.22),moss*.55).Shade(1+n*.18);
        return new Vertex(new V3(x,y,z),normal,color);
    }
    Mesh BuildPebbles() {
        Mesh m=new Mesh();Random random=new Random(37);
        for(int i=0;i<70;i++) {
            double x=random.NextDouble()*5.6-2.8,z=random.NextDouble()*4-2;
            if(!InPool(new V3(x,0,z),.94)||StoneHeight(x,z)>.03)continue;
            double size=.035+random.NextDouble()*.085;
            Geo.Add(m,Geo.Ellipsoid(new V3(x,-.17,z),new V3(size,size*.5,size*.75),
                Tint.Mix(new Tint(.39,.42,.34),new Tint(.72,.68,.53),random.NextDouble()),10,6));
        }
        Geo.Add(m,Geo.Ellipsoid(new V3(1.67,-.015,-.97),new V3(.50,.25,.36),new Tint(.48,.51,.42),18,10));
        Geo.Add(m,Geo.Ellipsoid(new V3(2.05,-.05,-.51),new V3(.29,.16,.24),new Tint(.62,.58,.45),16,8));
        return m;
    }
    Mesh BuildPlants() {
        Mesh m=new Mesh();Random random=new Random(9);
        for(int i=0;i<9;i++) {
            double x=1.50+random.NextDouble()*.32,z=-1.26+random.NextDouble()*.20,h=.48+random.NextDouble()*.60;
            double lean=(random.NextDouble()-.5)*.50;
            for(int j=0;j<8;j++) {
                double a=j/8.0,b=(j+1)/8.0;
                V3 p=new V3(x+lean*a*a,-.10+h*a,z+.06*a*a);
                V3 q=new V3(x+lean*b*b,-.10+h*b,z+.06*b*b);
                double wa=.027*Math.Sin(a*Math.PI),wb=.027*Math.Sin(b*Math.PI);
                Tint color=Tint.Mix(new Tint(.22,.33,.16),new Tint(.42,.51,.25),a);
                m.Flat(p+new V3(wa,0,0),p-new V3(wa,0,0),q-new V3(wb,0,0),color);
                m.Flat(p+new V3(wa,0,0),q-new V3(wb,0,0),q+new V3(wb,0,0),color);
            }
        }
        return m;
    }
    internal void DrawSolid() {
        Gpu.UseProgram(shader);Gpu.Uniform1f(materialUniform,0);bed.Draw();pebbles.Draw();
        Gpu.Uniform1f(materialUniform,1);stone.Draw();
        Gpu.Uniform1f(materialUniform,2);plants.Draw();Gpu.UseProgram(0);
    }
    internal void DrawWater(Brain brain,double time) {
        GL.glEnable(GL.BLEND);GL.glBlendFunc(GL.SRC_ALPHA,GL.ONE_MINUS_SRC_ALPHA);
        GL.glDisable(GL.LIGHTING);
        DrawWaterSides();GL.glDepthMask(0);
        Gpu.UseProgram(shader);Gpu.Uniform1f(materialUniform,3);Gpu.Uniform1f(timeUniform,(float)time);
        DrawWaterSurface(time);Gpu.UseProgram(0);
        GL.glLineWidth(1.1f);
        foreach(Ripple r in brain.Ripples) {
            double alpha=(1-r.Age/2.5)*.35;
            Geo.Ring(r.Position.X,.081,r.Position.Z,.08+r.Age*.35,new Tint(.85,.97,.89,alpha));
        }
        DrawCaustics(time);GL.glEnable(GL.LIGHTING);GL.glDepthMask(1);GL.glDisable(GL.BLEND);
        foreach(Pellet p in brain.Food) {
            GL.glPushMatrix();GL.glTranslated(p.Position.X,.079+Math.Sin(time*2+p.Position.X)*.008,p.Position.Z);
            foodMesh.Draw();GL.glPopMatrix();
        }
    }
    void DrawWaterSurface(double time) {
        GL.glBegin(GL.TRIANGLES);
        for(int i=0;i<100;i++) {
            double a=i*2*Math.PI/100,b=(i+1)*2*Math.PI/100;V3 p=Outline(a,.067),q=Outline(b,.067);
            new Tint(.28,.65,.57,.37).Apply();GL.glVertex3d(0,.067,0);
            new Tint(.38,.73,.65,.45).Apply();GL.glVertex3d(p.X,p.Y,p.Z);GL.glVertex3d(q.X,q.Y,q.Z);
        }
        GL.glEnd();
    }
    void DrawWaterSides() {
        GL.glBegin(GL.TRIANGLES);
        for(int i=0;i<100;i++) {
            double a=i*2*Math.PI/100,b=(i+1)*2*Math.PI/100;V3 p=Outline(a,.067),q=Outline(b,.067);
            new Tint(.28,.54,.48,1).Apply();
            GL.glVertex3d(p.X,p.Y,p.Z);GL.glVertex3d(q.X,q.Y,q.Z);GL.glVertex3d(q.X,-.19,q.Z);
            GL.glVertex3d(p.X,p.Y,p.Z);GL.glVertex3d(q.X,-.19,q.Z);GL.glVertex3d(p.X,-.19,p.Z);
        }
        GL.glEnd();
    }
    void DrawCaustics(double time) {
        new Tint(.79,.95,.84,.15).Apply();GL.glBegin(GL.LINES);
        for(int i=0;i<32;i++) {
            double x=Math.Sin(i*7.8)*2.6,z=Math.Cos(i*3.4)*1.9;
            if(!InPool(new V3(x,0,z),.9)||StoneHeight(x,z)>.05)continue;
            double w=.10+.035*Math.Sin(time*.9+i),drift=Math.Sin(time*.4+i)*.035;
            GL.glVertex3d(x-w,.076,z+drift);GL.glVertex3d(x+w,.076,z+drift+.025);
        }
        GL.glEnd();
    }
    public void Dispose() {foreach(Mesh m in meshes)m.Dispose();Gpu.DeleteProgram(shader);}
}
}
