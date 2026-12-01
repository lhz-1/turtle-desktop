using System;
using System.IO;
using System.Windows.Forms;

namespace TurtleIsle {
internal static class Program {
    [STAThread] static void Main(string[] args) {
        Native.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException+=delegate(object sender,System.Threading.ThreadExceptionEventArgs e){Report(e.Exception);};
        try {
            if(args.Length>0&&args[0]=="--self-test") {Verification.RunLogic(args.Length>1?args[1]:"self-test.txt");return;}
            using(MainWindow window=new MainWindow()) {
                if(args.Length>1&&args[0]=="--verify") {window.VerifyMode=true;Verification.Attach(window,args[1]);}
                Application.Run(window);
            }
        } catch(Exception e){Report(e);}
    }
    static void Report(Exception e) {
        string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"error.log");
        try{File.AppendAllText(file,DateTime.Now+" "+e+Environment.NewLine);}catch(IOException){}
        MessageBox.Show("龟屿暂时无法运行：\n"+e.Message+"\n\n详细信息："+file,"龟屿",MessageBoxButtons.OK,MessageBoxIcon.Error);
    }
}
}
