using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
class BootTest{
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    static BindingFlags mask=BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    [STAThread] static void Main(string[] argv){
        string path=Path.GetFullPath(argv[0]);
        var a=Assembly.LoadFrom(path);
        Type type=a.GetType("PulseDesktop.Island",true);
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Boot-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var win=(Window)Activator.CreateInstance(type,mask,null,new object[]{true,root,-1},null);
        win.Title="Pulse hidden QA";win.ShowActivated=false;
        type.GetField("checkStarted",mask).SetValue(win,true);
        type.GetField("nativeTest",mask).SetValue(win,true);
        Action<bool> guard=on=>type.GetMethod("Protect",mask).Invoke(win,new object[]{on,false});
        var old=GetForegroundWindow();
        bool failed=false;
        IntPtr h=IntPtr.Zero;
        Action<string> status=tag=>{
            int style=GetWindowLong(h,-20);
            failed|=(style&0x40080)!=0x80;
            Console.WriteLine("{0} IsVisible={1} Visibility={2} Native={3} focusUnchanged={4} ExStyle={5:X8}",tag,win.IsVisible,win.Visibility,IsWindowVisible(h),old==GetForegroundWindow(),style);
        };
        win.Loaded+=(o,e)=>{
            if(h!=IntPtr.Zero)return;
            h=new WindowInteropHelper(win).Handle;
            status("loaded");
            guard(true);status("protect");
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
            int n=0;
            timer.Tick+=delegate{
                n++;
                if(n==1){status("first tick");failed|=IsWindowVisible(h);guard(true);status("recheck");failed|=IsWindowVisible(h);}
                if(n==2){guard(false);status("resume");failed|=!IsWindowVisible(h);}
                if(n==3){guard(true);status("enter again");failed|=IsWindowVisible(h);}
                if(n==4){timer.Stop();win.Close();}
            };
            timer.Start();
        };
        app.Run(win);
        Console.WriteLine(failed?"FAIL":"PASS");
        Environment.ExitCode=failed?2:0;
    }
}
