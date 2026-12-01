using System;
using System.Collections.Generic;

namespace TurtleIsle {
internal sealed class TurtleModel : IDisposable {
    readonly List<Mesh> parts=new List<Mesh>();
    Mesh shell,body,head,neck,leg,eye,iris,pupil,glint,jaw,tail,stripes,claws;
    internal int Triangles { get { int n=0;foreach(Mesh m in parts) n+=m.Triangles;return n; } }
    readonly Tint skin=new Tint(.215,.235,.165);
    internal TurtleModel() {
        shell=Keep(Shell.Create());
        body=Keep(Geo.Ellipsoid(new V3(0,.2,0),new V3(.64,.20,.91),new Tint(.20,.205,.14),32,14));
        head=Keep(Geo.Ellipsoid(new V3(0,0,.04),new V3(.205,.16,.31),skin,28,16));
        jaw=Keep(Geo.Ellipsoid(new V3(0,-.071,.13),new V3(.177,.075,.22),new Tint(.34,.34,.22),24,10));
        eye=Keep(Geo.Ellipsoid(new V3(0,0,0),new V3(.046,.049,.047),new Tint(.065,.075,.047),16,10));
        iris=Keep(Geo.Ellipsoid(new V3(0,0,0),new V3(.038,.038,.014),new Tint(.66,.59,.28),16,10));
        pupil=Keep(Geo.Ellipsoid(new V3(0,0,0),new V3(.022,.026,.009),new Tint(.025,.031,.022),14,10));
        glint=Keep(Geo.Ellipsoid(new V3(0,0,0),new V3(.009,.009,.006),new Tint(.94,.96,.83),10,6));
        neck=new Mesh();Geo.Tube(neck,new V3(0,0,0),new V3(0,0,1),.142,.126,skin,24);neck=Keep(neck);
        tail=new Mesh();Geo.Tube(tail,new V3(0,.15,-.82),new V3(.05,.105,-1.43),.09,.007,skin,14);tail=Keep(tail);
        BuildLeg();stripes=Keep(BuildStripes());
    }
    Mesh Keep(Mesh mesh) { mesh.Bake();parts.Add(mesh);return mesh; }
    void BuildLeg() {
        leg=new Mesh();
        Geo.Add(leg,Geo.Ellipsoid(new V3(.13,0,.02),new V3(.23,.115,.145),skin,18,10));
        Geo.Add(leg,Geo.Ellipsoid(new V3(.31,-.065,.12),new V3(.15,.074,.19),skin.Shade(.88),18,10));
        for(int i=0;i<4;i++) {
            double x=.21+i*.063;
            Geo.Tube(leg,new V3(x,-.08,.18),new V3(x+.025,-.10,.34-Math.Abs(i-1.5)*.035),.035,.016,skin,8);
        }
        for(int i=0;i<16;i++) {
            double a=i*2.4;
            Geo.Add(leg,Geo.Ellipsoid(new V3(.18+.13*Math.Cos(a),.055,.07+.10*Math.Sin(a)),
                new V3(.026,.012,.032),skin.Shade(1.18),6,4));
        }
        leg=Keep(leg);claws=new Mesh();
        for(int i=0;i<4;i++) {
            double x=.235+i*.063,z=.34-Math.Abs(i-1.5)*.035;
            Geo.Tube(claws,new V3(x,-.10,z),new V3(x+.006,-.115,z+.072),.014,.001,new Tint(.63,.58,.39),7);
        }
        claws=Keep(claws);
    }
    Mesh BuildStripes() {
        Mesh m=new Mesh();Tint gold=new Tint(.61,.61,.34);
        for(int side=-1;side<=1;side+=2) {
            for(int k=0;k<3;k++) for(int i=0;i<15;i++) {
                double z=-.23+i*.029,z2=z+.029;
                double y=.07-k*.058+.014*Math.Sin(z*13+k),y2=.07-k*.058+.014*Math.Sin(z2*13+k);
                double x=side*.203*Math.Sqrt(Math.Max(.1,1-Math.Pow((z-.04)/.33,2)-Math.Pow(y/.19,2)));
                double x2=side*.203*Math.Sqrt(Math.Max(.1,1-Math.Pow((z2-.04)/.33,2)-Math.Pow(y2/.19,2)));
                Geo.Tube(m,new V3(x,y,z),new V3(x2,y2,z2),.008,.008,gold,5);
            }
            Geo.Add(m,Geo.Ellipsoid(new V3(side*.087,.061,.315),new V3(.014,.009,.006),new Tint(.07,.08,.05),8,5));
        }
        return m;
    }
    internal void Draw(Brain b,double time) {
        GL.glPushMatrix();GL.glTranslated(b.Position.X,b.Ground+.02,b.Position.Z);
        GL.glRotated(b.Heading*180/Math.PI,0,1,0);GL.glScaled(.69,.69,.69);
        GL.glRotated(b.Pitch,1,0,0);
        double breath=Math.Sin(time*1.8)*.006;
        GL.glTranslated(0,breath,0);body.Draw();tail.Draw();
        DrawLegs(b,time);DrawHead(b,time);
        GL.glMaterialf(GL.FRONT_AND_BACK,GL.SHININESS,b.InWater?48:12);
        GL.glMaterialfv(GL.FRONT_AND_BACK,GL.SPECULAR,new float[] {.18f,.17f,.12f,1});
        shell.Draw();
        GL.glMaterialfv(GL.FRONT_AND_BACK,GL.SPECULAR,new float[] {0,0,0,1});GL.glPopMatrix();
    }
    void DrawLegs(Brain b,double time) {
        for(int i=0;i<4;i++) {
            int side=i%2==0?-1:1;bool front=i<2;
            double gait=Math.Sin(b.WalkPhase+(i==0||i==3?0:Math.PI))*b.Motion;
            GL.glPushMatrix();GL.glTranslated(side*(.48-.075*(1-b.Extension)),.17,front?.53:-.56);
            GL.glScaled(side,1,front?1:-1);GL.glRotated(gait*22,0,1,0);
            GL.glRotated(Math.Max(0,gait)*18,1,0,0);leg.Draw();claws.Draw();GL.glPopMatrix();
        }
    }
    void DrawHead(Brain b,double time) {
        double extension=b.Extension;
        GL.glPushMatrix();GL.glTranslated(0,.35,.68);
        GL.glRotated(b.HeadTurn*180/Math.PI,0,1,0);
        GL.glRotated(b.Mode==Mood.Basking?-8:0,1,0,0);
        GL.glPushMatrix();GL.glScaled(1,1,.12+.53*extension);neck.Draw();GL.glPopMatrix();
        GL.glTranslated(0,0,.08+.57*extension);head.Draw();stripes.Draw();
        GL.glPushMatrix();GL.glTranslated(0,-.04,-.08);GL.glRotated(-b.Mouth*28,1,0,0);
        GL.glTranslated(0,.04,.08);jaw.Draw();GL.glPopMatrix();
        double blink=b.Mode==Mood.Sleeping?.08:(Math.Sin(time*.61)>.995?.12:1);
        for(int side=-1;side<=1;side+=2) DrawEye(side,blink);
        GL.glPopMatrix();
    }
    void DrawEye(int side,double blink) {
        GL.glPushMatrix();GL.glTranslated(side*.172,.068,.16);GL.glRotated(side*58,0,1,0);
        GL.glScaled(1,blink,1);eye.Draw();GL.glTranslated(0,0,.037);iris.Draw();
        GL.glTranslated(0,0,.011);pupil.Draw();GL.glTranslated(-.01,.013,.008);glint.Draw();GL.glPopMatrix();
    }
    public void Dispose() { foreach(Mesh m in parts)m.Dispose(); }
}
}
