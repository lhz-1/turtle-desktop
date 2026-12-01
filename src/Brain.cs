using System;
using System.Collections.Generic;

namespace TurtleIsle {
internal enum Mood { Basking,Hidden,Peeking,Curious,Chasing,Biting,Eating,Swimming,Returning,Sleeping }
internal sealed class Pellet { internal V3 Position;internal double Age;internal Pellet(V3 p){Position=p;} }
internal sealed class Ripple { internal V3 Position;internal double Age;internal Ripple(V3 p){Position=p;} }
internal sealed class Brain {
    internal V3 Position=new V3(-.57,0,-.36),Pointer;
    internal double Heading=.16,HeadTurn,LookPitch,Extension=1,Mouth,WalkPhase,Motion,Pitch,Ground,TurnEffort;
    internal Mood Mode=Mood.Basking;
    internal bool PointerInside,Paused,Feeding,LowPower=true;
    internal double Time,StateTime,LastTouch,Trust=.1,Meals;
    internal readonly List<Pellet> Food=new List<Pellet>();
    internal readonly List<Ripple> Ripples=new List<Ripple>();
    double scareAt=-10,pointerSpeed,lastMove=-10,lastSplash=-10,idleDuration=25,nextWander,nextGaze=2,gazeTarget,turnWarmup,travelTurn;
    readonly Random random;
    bool wasNear;
    V3 destination=new V3(1.3,0,.6),oldPointer;
    internal Brain(int? seed=null) {
        random=seed.HasValue?new Random(seed.Value):new Random();
        idleDuration=16+random.NextDouble()*22;
        if(random.NextDouble()<.5) {
            Mode=Mood.Swimming;Position=RandomWater();destination=RandomWater();
            Heading=random.NextDouble()*Math.PI*2;nextWander=3+random.NextDouble()*5;
        }
        Ground=Habitat.StoneHeight(Position.X,Position.Z);
    }
    internal bool InWater { get { return Ground<.10; } }
    internal bool Moving { get { return Mode==Mood.Swimming||Mode==Mood.Returning||Mode==Mood.Chasing; } }
    internal int TargetFps { get { return Paused?2:(!LowPower||Moving||Food.Count>0||PointerInside?30:20); } }
    internal string Status {
        get {
            switch(Mode) {
                case Mood.Hidden:return "吓了一跳，先躲一下";
                case Mood.Peeking:return "偷偷看看你还在不在";
                case Mood.Curious:return "这个东西……能吃吗？";
                case Mood.Chasing:return "等等，让我咬一口";
                case Mood.Biting:return "啊呜！差一点就咬到了";
                case Mood.Eating:return "找到好吃的了";
                case Mood.Swimming:return "在水里，悠闲地逛一逛";
                case Mood.Returning:return "还是石头上舒服";
                case Mood.Sleeping:return "暖暖的，眯一会儿";
                default:return "在石头上，暖暖地晒太阳";
            }
        }
    }
    internal void PointerAt(V3 p,bool inside,double speed) {
        Pointer=p;PointerInside=inside;pointerSpeed=speed;
        if((p-oldPointer).Length>.025) {lastMove=Time;if(inside)LastTouch=Time;}
        oldPointer=p;
    }
    internal void Startle() {
        if(Paused||Time-scareAt<1.8)return;
        scareAt=Time;LastTouch=Time;Set(Mood.Hidden);wasNear=true;
    }
    internal void RequestActivity(Mood mood) {
        Paused=false;Feeding=false;PointerInside=false;LastTouch=Time;
        if(mood==Mood.Hidden)Startle();else Set(mood==Mood.Basking?Mood.Returning:mood);
    }
    internal bool Feed(V3 p) {
        if(Paused||Food.Count>=8||!Habitat.InPool(p))return false;
        if(Habitat.StoneHeight(p.X,p.Z)>.12)return false;
        Food.Add(new Pellet(new V3(p.X,.075,p.Z)));Splash(p);
        LastTouch=Time;if(Mode!=Mood.Hidden)Set(Mood.Swimming);return true;
    }
    internal void Splash(V3 p) { if(Ripples.Count>=12)Ripples.RemoveAt(0);Ripples.Add(new Ripple(p)); }
    internal void Set(Mood mood) {
        if(Mode==mood)return;Mode=mood;StateTime=0;
        if(mood==Mood.Basking||mood==Mood.Swimming)idleDuration=16+random.NextDouble()*22;
        if(mood==Mood.Swimming){destination=RandomWater();nextWander=3+random.NextDouble()*5;}
    }
    internal void Tick(double dt) {
        if(Paused)return;dt=Geo.Clamp(dt,0,.1);Time+=dt;StateTime+=dt;
        AgeEffects(dt);ReactToPointer();UpdateMood(dt);UpdatePose(dt);
    }
    void AgeEffects(double dt) {
        for(int i=Food.Count-1;i>=0;i--) { Food[i].Age+=dt;if(Food[i].Age>45)Food.RemoveAt(i); }
        for(int i=Ripples.Count-1;i>=0;i--) {Ripples[i].Age+=dt;if(Ripples[i].Age>2.5)Ripples.RemoveAt(i);}
    }
    void ReactToPointer() {
        double distance=(Pointer-Position).Length;
        bool near=PointerInside&&distance<1.25&&!Feeding;
        if(near&&!wasNear&&Time-scareAt>3.8)Startle();
        else if(near&&pointerSpeed>5&&Time-lastMove<.15&&Time-scareAt>3.8)Startle();
        wasNear=near;
        if(!near&&(Mode==Mood.Curious||Mode==Mood.Chasing))Set(Mood.Returning);
    }
    void UpdateMood(double dt) {
        bool near=PointerInside&&(Pointer-Position).Length<1.6&&!Feeding;
        switch(Mode) {
            case Mood.Hidden:if(StateTime>1.25+(1-Trust)*.5)Set(Mood.Peeking);break;
            case Mood.Peeking:if(StateTime>1.65)Set(near?Mood.Curious:Mood.Basking);break;
            case Mood.Curious:
                Trust=Math.Min(.8,Trust+dt*.007);
                if(StateTime>1.0)Set(Mood.Chasing);break;
            case Mood.Chasing:
                double d=(Pointer-Position).Length;
                if(d<.92&&Facing(Pointer))Set(Mood.Biting);else Travel(Pointer,dt,.36);break;
            case Mood.Biting:if(StateTime>.8)Set(near?Mood.Curious:Mood.Returning);break;
            case Mood.Eating:
                if(StateTime>1.4)Set(Food.Count>0?Mood.Swimming:Mood.Returning);break;
            case Mood.Swimming:Swim(dt);break;
            case Mood.Returning:
                if(Travel(new V3(-.57,0,-.36),dt,.34))Set(Mood.Basking);break;
            case Mood.Basking:
                if(Food.Count>0)Set(Mood.Swimming);
                else if(StateTime>idleDuration)Set(Mood.Swimming);break;
            case Mood.Sleeping:if(near||Food.Count>0)Set(Food.Count>0?Mood.Swimming:Mood.Peeking);break;
        }
    }
    void Swim(double dt) {
        if(Food.Count>0) {
            int nearest=0;double distance=100;
            for(int i=0;i<Food.Count;i++) {double d=(Food[i].Position-Position).Length;if(d<distance){distance=d;nearest=i;}}
            bool reached=Travel(Food[nearest].Position,dt,.48);
            if((reached||distance<.90)&&Facing(Food[nearest].Position)) {
                Splash(Food[nearest].Position);Food.RemoveAt(nearest);Meals++;Trust=Math.Min(.8,Trust+.04);Set(Mood.Eating);
            }
        } else {
            bool reached=Travel(destination,dt,.32);
            if(StateTime>idleDuration)Set(Mood.Returning);
            else if(reached||StateTime>nextWander){destination=RandomWater();nextWander=StateTime+3+random.NextDouble()*6;}
        }
    }
    bool Facing(V3 target) {
        return Math.Abs(Wrap(Math.Atan2(target.X-Position.X,target.Z-Position.Z)-Heading))<.43;
    }
    V3 RandomWater() {
        for(int i=0;i<64;i++) {
            V3 p=new V3(random.NextDouble()*4.9-2.45,0,random.NextDouble()*3.5-1.75);
            if(Habitat.InPool(p,.82)&&Habitat.StoneHeight(p.X,p.Z)<.02)return p;
        }
        return new V3(1.8,0,.65);
    }
    bool Travel(V3 target,double dt,double speed) {
        V3 difference=target-Position;difference.Y=0;
        if(difference.Length<.09)return true;
        double angle=Math.Atan2(difference.X,difference.Z),delta=Wrap(angle-Heading);travelTurn=delta;
        double effort=Geo.Clamp(delta,-1,1);
        TurnEffort+=(effort-TurnEffort)*Math.Min(1,dt*4);
        if(Math.Abs(delta)>.16)turnWarmup+=dt;else turnWarmup=Math.Max(0,turnWarmup-dt*2);
        double push=Geo.Smooth(.24,.60,turnWarmup)*(.22+.78*Math.Pow(Math.Sin(WalkPhase),2));
        Heading+=Geo.Clamp(delta,-dt*.95*push,dt*.95*push);
        if(Math.Abs(delta)<1.1) {
            double pulse=InWater?.38+.62*Math.Pow(Math.Sin(WalkPhase),2):.72+.28*Math.Sin(WalkPhase*2);
            double turnPenalty=1-.65*Math.Abs(delta)/1.1;
            V3 next=Position+new V3(Math.Sin(Heading),0,Math.Cos(Heading))*Math.Min(difference.Length,speed*dt*pulse*turnPenalty);
            if(Habitat.InPool(next,.85))Position=next;
        }
        return false;
    }
    void UpdatePose(double dt) {
        double extension=Mode==Mood.Hidden?.03:Mode==Mood.Peeking?.24+.65*Geo.Smooth(.2,1.65,StateTime):1;
        Extension+=(extension-Extension)*Math.Min(1,dt*(Mode==Mood.Hidden?23:3.6));
        Mouth=(Mode==Mood.Biting?Math.Sin(Math.Min(1,StateTime/.8)*Math.PI):
            Mode==Mood.Eating?.35+.3*Math.Sin(StateTime*16):0);
        if(Time>nextGaze){gazeTarget=(random.NextDouble()-.5)*.55;nextGaze=Time+2.5+random.NextDouble()*4;}
        double turn=PointerInside?Wrap(Math.Atan2(Pointer.X-Position.X,Pointer.Z-Position.Z)-Heading):Moving?travelTurn*.65:gazeTarget;
        HeadTurn+=(Geo.Clamp(turn,-.55,.55)-HeadTurn)*Math.Min(1,dt*3);
        double lift=Mode==Mood.Hidden?-.08:Mode==Mood.Peeking?.08:Mode==Mood.Basking?.08+.04*Math.Sin(Time*.8):.025;
        LookPitch+=(lift-LookPitch)*Math.Min(1,dt*2.5);
        Motion+=((Moving?1:0)-Motion)*Math.Min(1,dt*3.5);WalkPhase+=dt*(InWater?2.9:2.4)*Motion;
        if(!Moving){TurnEffort*=Math.Max(0,1-dt*3);turnWarmup=0;}
        Ground=Habitat.StoneHeight(Position.X,Position.Z);
        V3 front=Position+new V3(Math.Sin(Heading),0,Math.Cos(Heading))*.25;
        double slope=(Habitat.StoneHeight(front.X,front.Z)-Ground)/.25;
        Pitch+=(-Math.Atan(slope)*180/Math.PI-Pitch)*Math.Min(1,dt*4);
        if(InWater&&Moving&&Time-lastSplash>.7){Splash(Position);lastSplash=Time;}
    }
    internal static double Wrap(double a) {while(a>Math.PI)a-=Math.PI*2;while(a< -Math.PI)a+=Math.PI*2;return a;}
}
}
