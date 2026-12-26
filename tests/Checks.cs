using System;
using System.Threading;
using LumaDock;
class Checks {
    static void Check(bool ok) { if(!ok) throw new Exception("Invariant failed"); }
    static void Main(string[] args) {
        for(int x=0;x<=100;x++) Check(Logic.Percent(Logic.Raw(x))==x);
        for(int i=0;i<5000;i++) {
            int y=Logic.Curve(i,12,72);
            Check(y>=12 && y<=72 && y<=Logic.Curve(i+1,12,72));
        }
        Check(Logic.Target(50,52,5,80)==50);
        Check(Logic.Target(50,53,5,80)==53);
        Check(Logic.Target(81,82,5,80)==80);
        Check(Logic.Target(4,3,5,80)==5);
        Check(Logic.Next(28,75)==29 && Logic.Next(28,10)==27);
        Check(Display.Matches(@"\\?\HID#VID_05AC&PID_1118&MI_07#example","07"));
        Check(!Display.Matches(@"\\?\HID#VID_05AC&PID_1118&MI_08#example","07"));
        Check(!Display.Matches(@"\\?\HID#VID_05AC&PID_9999&MI_07#example","07"));
        Console.WriteLine("Logic checks passed");
        if(args.Length==0) return;
        var device=Display.Find();
        if(device==null) throw new Exception("No supported display");
        int old=device.ReadRaw(), percent=device.Read();
        Console.WriteLine("Hardware {0}%",percent);
        var sensor=device.Sensor().GetAwaiter().GetResult();
        if(sensor!=null) {
            Thread.Sleep(1100);
            var r=sensor.GetCurrentReading();
            Console.WriteLine("Lux {0}",r==null?"n/a":r.IlluminanceInLux.ToString());
            sensor.ReportInterval=0;
        }
        if(args[0]!="--roundtrip") return;
        int target=percent>95?percent-2:percent+2;
        try {
            device.WriteRaw(Logic.Raw(target));
            Thread.Sleep(500);
            int read=device.Read();
            Console.WriteLine("Target {0}, got {1}",target,read);
            Check(Math.Abs(target-read)<=1);
        } finally {
            device.WriteRaw(old);
            Thread.Sleep(500);
            Console.WriteLine("Restored {0}%",device.Read());
            Check(device.Read()==percent);
        }
    }
}
