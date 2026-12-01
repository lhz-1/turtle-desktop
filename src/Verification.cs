using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace TurtleIsle {
internal static class Verification {
    static void Check(bool condition,string message,List<string> results) {
        results.Add((condition?"PASS ":"FAIL ")+message);
        if(!condition)throw new InvalidOperationException(message);
    }
    internal static void RunLogic(string file) {
        List<string> results=new List<string>();
        try {
            TestRandom(results);TestInteractions(results);TestRequestedActivities(results);TestTurnTiming(results);TestBounds(results);
            results.Add("PASS all logic checks");
        } catch(Exception e){results.Add("FAIL "+e.Message);}
        File.WriteAllLines(file,results);
    }
    static void TestRandom(List<string> results) {
        int swimming=0,basking=0;
        for(int i=0;i<100;i++) {
            Brain b=new Brain(i);if(b.Mode==Mood.Swimming)swimming++;else basking++;
            Check(Habitat.InPool(b.Position),"spawn stays in habitat seed="+i,results);
            if(b.Mode==Mood.Swimming)Check(b.Ground<.1,"water spawn matches swimming seed="+i,results);
        }
        Check(swimming>20&&basking>20,"both random initial activities are present: "+swimming+" / "+basking,results);
    }
    static void TestInteractions(List<string> results) {
        Brain b=new Brain(1);b.Position=new V3(-.57,0,-.36);b.Set(Mood.Basking);
        b.PointerAt(b.Position+new V3(0,0,.6),true,0);b.Tick(.05);
        Check(b.Mode==Mood.Hidden&&b.Extension<.1,"approach causes fast head withdrawal",results);
        for(int i=0;i<46;i++){b.PointerAt(b.Pointer,true,0);b.Tick(.1);}
        Check(b.Mode==Mood.Chasing||b.Mode==Mood.Biting||b.Mode==Mood.Curious,"quiet hover restores curiosity",results);
        Check(b.Extension>.8,"neck extends again after quiet hover",results);
        Check(b.Trust>.1,"quiet interaction increases familiarity",results);
        Brain fast=new Brain(1);fast.Position=new V3(-.57,0,-.36);fast.Set(Mood.Basking);
        fast.PointerAt(fast.Position+new V3(0,0,.65),true,10);
        for(int i=0;i<80;i++)fast.Tick(.1);
        Check(fast.Mode!=Mood.Hidden,"old mouse speed cannot repeatedly startle a stationary hover",results);
        double old=b.Time;b.Paused=true;b.Tick(.1);Check(b.Time==old,"pause freezes simulation",results);b.Paused=false;
        b.PointerAt(b.Pointer,false,0);b.Set(Mood.Basking);Check(b.TargetFps==20,"idle frame rate is bounded",results);
        b.Set(Mood.Swimming);Check(b.TargetFps==30,"movement uses 30 fps",results);
    }
    static void TestBounds(List<string> results) {
        Brain b=new Brain(1);V3 water=new V3(1.8,0,.6);
        Check(!b.Feed(new V3(30,0,30)),"feeding outside habitat rejected",results);
        Check(!b.Feed(new V3(-.6,0,-.4)),"feeding on dry rock rejected",results);
        for(int i=0;i<100;i++)b.Feed(water);
        Check(b.Food.Count==8,"food allocations capped at 8",results);
        for(int i=0;i<200;i++)b.Splash(water);
        Check(b.Ripples.Count==12,"ripple allocations capped at 12",results);
        foreach(Pellet p in b.Food)p.Age=46;b.Tick(.1);
        Check(b.Food.Count==0,"old food is reclaimed",results);
        for(int i=0;i<12000;i++)b.Tick(.05);
        Check(Habitat.InPool(b.Position),"10 minute autonomous simulation stays bounded",results);
        Point fitted=Settings.Fit(new Point(9000,-9000),new Size(420,360),new Rectangle(0,0,1920,1040));
        Check(fitted.X<=1500&&fitted.Y>=0,"saved window position is clamped to display",results);
    }
    static void TestTurnTiming(List<string> results) {
        Brain b=new Brain(2);b.Position=new V3(1.8,0,.6);b.Heading=Math.PI/2;b.Set(Mood.Returning);
        double heading=b.Heading;
        for(int i=0;i<4;i++)b.Tick(.05);
        Check(Math.Abs(b.Heading-heading)<.0001,"body holds direction during initial leg push",results);
        Check(b.Motion>.2&&b.WalkPhase>0&&Math.Abs(b.TurnEffort)>.05,"leg activity precedes body rotation",results);
        for(int i=0;i<35;i++)b.Tick(.05);
        Check(Math.Abs(b.Heading-heading)>.05,"body turns after leg push",results);
    }
    static void TestRequestedActivities(List<string> results) {
        Brain b=new Brain(2);b.Position=new V3(1.8,0,.6);b.Paused=true;b.Feeding=true;b.PointerInside=true;
        V3 position=b.Position;b.RequestActivity(Mood.Basking);
        Check(!b.Paused&&!b.Feeding&&!b.PointerInside,"interaction resumes activity and releases feeding mode",results);
        Check(b.Mode==Mood.Returning&&(b.Position-position).Length<.0001,"basking command walks home without teleporting",results);
        b.RequestActivity(Mood.Swimming);Check(b.Mode==Mood.Swimming,"swimming command starts water activity",results);
        b.RequestActivity(Mood.Hidden);b.Tick(.05);
        Check(b.Mode==Mood.Hidden&&b.Extension<.1,"shell tap interaction withdraws the head",results);
    }
    internal static void Attach(MainWindow window,string directory) {
        Directory.CreateDirectory(directory);
        SceneView scene=window.Scene;
        OpenGlSceneView glScene=scene as OpenGlSceneView;
        Timer probe=new Timer();probe.Interval=1000;int stage=0;
        Stopwatch watch=Stopwatch.StartNew();
        List<string> report=new List<string>();double baselinePrivate=0,baselineWorking=0;
        window.Shown+=delegate {
            if(window.Preferences.Compact)window.ToggleDesktop();
            window.Scene.Brain.Position=new V3(-.57,0,-.36);window.Scene.Brain.Set(Mood.Basking);
            window.Scene.Brain.Heading=.16;window.Scene.Brain.Extension=1;window.Scene.Brain.HeadTurn=0;
            window.Scene.Brain.Ground=Habitat.StoneHeight(-.57,-.36);probe.Start();
        };
        probe.Tick+=delegate {
            stage++;
            try {
                if(stage==2) {
                    CaptureWindow(window,Path.Combine(directory,"garden.png"));
                    scene.CapturePng(Path.Combine(directory,"scene.png"));
                    if(glScene==null)report.Add("renderer=GDI+ (2D)");
                    else {
                        CaptureDetail(glScene,Path.Combine(directory,"model-detail.png"));
                        report.Add("renderer="+glScene.RendererName);
                        report.Add("triangles="+(glScene.Turtle.Triangles+glScene.Habitat.Triangles));
                        report.Add("gl_error="+GL.glGetError());
                    }
                    Metrics(report,"initial",out baselinePrivate,out baselineWorking);
                }
                if(stage==4) {
                    scene.Brain.Set(Mood.Hidden);scene.Brain.Tick(.1);scene.Render();
                    scene.CapturePng(Path.Combine(directory,"withdrawn.png"));
                    if(glScene==null) {
                        CheckFeedingClicks(scene,report);
                        scene.CapturePng(Path.Combine(directory,"fed.png"));
                    } else scene.Brain.Feed(new V3(1.8,0,.6));
                }
                if(stage==7) {window.ToggleDesktop();window.Scene.Render();}
                if(stage==9) {
                    CaptureWindow(window,Path.Combine(directory,"desktop.png"));
                    if(glScene==null) {
                        CheckFeedingClicks(scene,report);
                        scene.CapturePng(Path.Combine(directory,"desktop-scene.png"));
                    }
                }
                if(stage==15) {
                    double a,b;Metrics(report,"after_interaction",out a,out b);
                    report.Add("private_delta_mb="+(a-baselinePrivate).ToString("F2"));
                    report.Add("working_delta_mb="+(b-baselineWorking).ToString("F2"));
                    report.Add("duration_seconds="+watch.Elapsed.TotalSeconds.ToString("F2"));
                    if(glScene!=null)report.Add("gl_error_final="+GL.glGetError());
                    report.Add("PASS render sample completed");
                    File.WriteAllLines(Path.Combine(directory,"render-report.txt"),report);probe.Stop();probe.Dispose();window.Close();
                }
            } catch(Exception e) {
                report.Add("FAIL "+e);File.WriteAllLines(Path.Combine(directory,"render-report.txt"),report);
                probe.Stop();probe.Dispose();window.Close();
            }
        };
    }
    static void CheckFeedingClicks(SceneView scene,List<string> report) {
        int before=scene.Brain.Food.Count;
        scene.Brain.Feeding=true;
        ClickScene(scene,Point.Empty);
        ClickScene(scene,scene.ToScreen(new V3(-.62,0,-.4)));
        string mode=scene.Desktop?"desktop":"garden";
        Check(scene.Brain.Food.Count==before,mode+" rejects clicks outside water and on the rock",report);
        ClickScene(scene,scene.ToScreen(new V3(1.8,0,.6)));
        Check(scene.Brain.Food.Count==before+1,mode+" water click places one pellet",report);
        scene.Brain.Feeding=false;
    }
    static void ClickScene(SceneView scene,Point point) {
        int position=(point.Y<<16)|(point.X&0xffff);
        Native.SendMessage(scene.Handle,0x201,1,position);
        Native.SendMessage(scene.Handle,0x202,0,position);
    }
    static void Metrics(List<string> report,string name,out double privateMb,out double workingMb) {
        using(Process p=Process.GetCurrentProcess()) {
            p.Refresh();privateMb=p.PrivateMemorySize64/1048576.0;workingMb=p.WorkingSet64/1048576.0;
            report.Add(name+"_private_mb="+privateMb.ToString("F2"));report.Add(name+"_working_mb="+workingMb.ToString("F2"));
            report.Add(name+"_cpu_seconds="+p.TotalProcessorTime.TotalSeconds.ToString("F3"));
        }
    }
    static void CaptureDetail(OpenGlSceneView scene,string file) {
        double yaw=scene.Yaw,elevation=scene.Elevation,zoom=scene.Zoom,ground=scene.Brain.Ground,heading=scene.Brain.Heading;
        V3 position=scene.Brain.Position;
        scene.Yaw=.25;scene.Elevation=1.15;scene.Zoom=1.2;
        scene.Brain.Position=new V3(0,0,0);scene.Brain.Ground=.13;scene.Brain.Heading=-.35;scene.RenderHabitat=false;
        scene.CapturePng(file);
        scene.Turtle.InvertV=true;scene.CapturePng(file.Replace(".png","-inverted.png"));scene.Turtle.InvertV=false;
        scene.RenderHabitat=true;
        scene.Yaw=yaw;scene.Elevation=elevation;scene.Zoom=zoom;
        scene.Brain.Position=position;scene.Brain.Ground=ground;scene.Brain.Heading=heading;scene.Render();
    }
    static void CaptureWindow(MainWindow window,string file) {
        using(Bitmap bitmap=new Bitmap(window.Width,window.Height)) {
            using(Graphics g=Graphics.FromImage(bitmap))g.CopyFromScreen(window.Location,Point.Empty,window.Size);
            bitmap.Save(file,ImageFormat.Png);
        }
    }
}
}
