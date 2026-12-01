using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TurtleIsle {
internal sealed class Settings {
    internal int DesktopWidth,Left=int.MinValue,Top=int.MinValue;
    internal bool Compact=true,LowPower=true,Topmost=true;
    readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.ini");
    internal Settings() {
        Rectangle work=Screen.PrimaryScreen.WorkingArea;
        DesktopWidth=(int)Geo.Clamp(work.Width*.22,320,680);
        if(!File.Exists(file))return;
        try {
            foreach(string line in File.ReadAllLines(file)) {
                string[] pair=line.Split('=');if(pair.Length!=2)continue;int number;
                switch(pair[0]) {
                    case "width":if(int.TryParse(pair[1],out number))DesktopWidth=(int)Geo.Clamp(number,280,900);break;
                    case "left":if(int.TryParse(pair[1],out number))Left=number;break;
                    case "top":if(int.TryParse(pair[1],out number))Top=number;break;
                    case "compact":Compact=pair[1]=="1";break;
                    case "lowpower":LowPower=pair[1]!="0";break;
                    case "topmost":Topmost=pair[1]!="0";break;
                }
            }
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal void Save(Point location) {
        try {
            File.WriteAllLines(file,new string[]{"width="+DesktopWidth,"left="+location.X,"top="+location.Y,
                "compact="+(Compact?1:0),"lowpower="+(LowPower?1:0),"topmost="+(Topmost?1:0)});
        } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
    internal static Point Fit(Point p,Size size,Rectangle area) {
        return new Point((int)Geo.Clamp(p.X,area.Left,Math.Max(area.Left,area.Right-size.Width)),
            (int)Geo.Clamp(p.Y,area.Top,Math.Max(area.Top,area.Bottom-size.Height)));
    }
}
}
