using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Threading;
using Windows.Devices.Sensors;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

[assembly:AssemblyVersion("0.2.0.0")]
[assembly:AssemblyProduct("NitSail")]

namespace NitSail {
    internal class App {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string SettingsKey=@"Software\NitSail";
        readonly string[] names={"MinAuto","MaxAuto","Design","Game","Night"};
        readonly int[] values={10,80,45,65,18};
        readonly string[] cn={"最低亮度","最高亮度","设计","游戏","夜间"};
        readonly string[] en={"Minimum","Maximum","Design","Gaming","Night"};
        readonly Slider[] controls=new Slider[5];
        readonly TextBlock[] labels=new TextBlock[5];
        readonly DispatcherTimer timer=new DispatcherTimer();
        readonly Window win;
        readonly RegistryKey settings;
        readonly bool demo;
        Forms.NotifyIcon tray;
        System.Drawing.Icon icon;
        IntPtr hwnd;
        bool chinese,automatic,updating,mini,prefs,busy,quitting,multiple,failed;
        readonly bool[] registered=new bool[3];
        int current=-1,goal=-1,mode=-1,revision,deviceEpoch;
        double lux=-1,filtered=-1;
        DateTime nextProbe,nextLux,nextRead,nextWrite,nextSensor;
        Display device;
        LightSensor sensor;
        string T(string zh,string english) { return chinese?zh:english; }
        TView Part<TView>(string name) where TView:class { return (TView)win.FindName(name); }
        Button Btn(string name) { return Part<Button>(name); }
        void Text(string name,string value) { Part<TextBlock>(name).Text=value; }
        static Brush Paint(string s) { return (Brush)new BrushConverter().ConvertFromString(s); }
        Slider Bar { get { return Part<Slider>("Bar"); } }
        CheckBox Auto { get { return Part<CheckBox>("Auto"); } }
        int ReadSetting(string key,int fallback) {
            if(demo) return fallback;
            object value=settings.GetValue(key);
            return value is int?(int)value:fallback;
        }
        void Save(string key,int value) {
            if(!demo) settings.SetValue(key,value,RegistryValueKind.DWord);
        }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr handle,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr handle,int id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
        static readonly uint ShowMessage=RegisterWindowMessage("NitSail.Show.8F8F4B09");
        delegate bool Visit(IntPtr window,IntPtr state);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visit callback,IntPtr state);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,System.Text.StringBuilder s,int length);
        static void RestorePanel() {
            var title=new System.Text.StringBuilder(64);
            EnumWindows((h,state)=>{
                if(GetWindowText(h,title,64)==0 || title.ToString()!="NitSail") return true;
                uint id;GetWindowThreadProcessId(h,out id);
                try {
                    using(var process=System.Diagnostics.Process.GetProcessById((int)id)) {
                        if(process.ProcessName=="NitSail") PostMessage(h,ShowMessage,IntPtr.Zero,IntPtr.Zero);
                    }
                } catch(ArgumentException) { }
                return true;
            }, IntPtr.Zero);
        }
        [STAThread]
        static void Main(string[] args) {
            bool mock=args.Contains("--demo");
            bool first;
            using(var singleton=new Mutex(true,mock?"Local\\NitSail.Preview":"Local\\NitSail.App",out first)) {
                if(!first) { if(!mock) RestorePanel(); return; }
                var application=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                try {
                    var app=new App(mock);
                    app.Start(args);
                    application.Run();
                } catch(Exception ex) {
                    MessageBox.Show(ex.GetBaseException().Message,"NitSail");
                    Environment.ExitCode=1;
                }
            }
        }
        App(bool preview) {
            demo=preview;
            var asm=Assembly.GetExecutingAssembly();
            using(var stream=asm.GetManifestResourceStream("Panel.xaml"))
                win=(Window)XamlReader.Load(stream);
            using(var stream=asm.GetManifestResourceStream("NitSail.ico"))
            using(var source=new System.Drawing.Icon(stream,Forms.SystemInformation.SmallIconSize))
                icon=(System.Drawing.Icon)source.Clone();
            using(var stream=asm.GetManifestResourceStream("NitSail.ico")) {
                var decoder=new IconBitmapDecoder(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                var image=decoder.Frames.OrderByDescending(x=>x.PixelWidth).First();
                image.Freeze();
                win.Icon=image;
                Part<Image>("Brand").Source=image;
            }
            if(!demo) settings=Registry.CurrentUser.CreateSubKey(SettingsKey);
            chinese=ReadSetting("Chinese",CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="zh"?1:0)==1;
            automatic=ReadSetting("Automatic",0)==1;
            for(int i=0;i<5;i++) {
                values[i]=Logic.Clamp(ReadSetting(names[i],values[i]),0,100);
                AddSetting(i);
            }
            values[1]=Math.Max(values[0],values[1]);
            win.Closing+=(s,e)=>{ if(!quitting) { e.Cancel=true;win.Hide(); } };
            Part<Grid>("Header").MouseLeftButtonDown+=(s,e)=>{ if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed) win.DragMove(); };
            Btn("Close").Click+=(s,e)=>win.Hide();
            Btn("Zoom").Click+=(s,e)=>{ mini=!mini; prefs=false; Layout(); };
            Btn("Prefs").Click+=(s,e)=>{ prefs=!prefs;Layout(); };
            Btn("Edit").Click+=(s,e)=>{ prefs=true;Layout(); };
            Btn("Lang").Click+=(s,e)=>{ chinese=!chinese;Save("Chinese",chinese?1:0);Translate(); };
            for(int i=2;i<5;i++) {
                int k=i;
                Btn(names[i]).Click+=(s,e)=>Manual(values[k],k);
            }
            Bar.ValueChanged+=(s,e)=>{ if(!updating) Manual((int)Math.Round(e.NewValue),-1); };
            RoutedEventHandler changeAuto=(s,e)=>{
                if(updating) return;
                automatic=Auto.IsChecked==true;
                Save("Automatic",automatic?1:0);
                mode=-1;revision++;goal=current;
                filtered=-1;nextLux=DateTime.MinValue;
                Render();
            };
            Auto.Checked+=changeAuto; Auto.Unchecked+=changeAuto;
            var login=Part<CheckBox>("Login");
            using(var run=Registry.CurrentUser.OpenSubKey(RunKey))
                login.IsChecked=!demo && run!=null && (string)run.GetValue("NitSail")==LoginCommand();
            RoutedEventHandler changeLogin=(s,e)=>{
                if(demo || updating) return;
                try {
                    using(var run=Registry.CurrentUser.CreateSubKey(RunKey)) {
                        if(login.IsChecked==true) run.SetValue("NitSail",LoginCommand());
                        else run.DeleteValue("NitSail",false);
                    }
                } catch { updating=true;login.IsChecked=login.IsChecked!=true;updating=false; MessageBox.Show(T("无法更改登录项","Could not update login item"),"NitSail"); }
            };
            login.Checked+=changeLogin; login.Unchecked+=changeLogin;
        }
        string LoginCommand() { return "\""+Assembly.GetExecutingAssembly().Location+"\" --tray"; }
        void AddSetting(int i) {
            var row=new DockPanel { Margin=new Thickness(0,4,0,4) };
            var label=labels[i]=new TextBlock { Width=84,VerticalAlignment=VerticalAlignment.Center };
            var value=new TextBlock { Width=51,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center };
            var slider=controls[i]=new Slider { Value=values[i] };
            DockPanel.SetDock(value,Dock.Right);
            row.Children.Add(label);row.Children.Add(value);row.Children.Add(slider);
            Part<StackPanel>(i<2?"Limits":"Values").Children.Add(row);
            slider.ValueChanged+=(s,e)=>{
                if(updating) return;
                int n=(int)Math.Round(e.NewValue);
                if(i==0) n=Math.Min(n,values[1]);
                if(i==1) n=Math.Max(n,values[0]);
                values[i]=n;Save(names[i],n);
                if(mode==i) Manual(n,i);
                nextLux=DateTime.MinValue;
                Render();
            };
        }
        void Start(string[] args) {
            hwnd=new WindowInteropHelper(win).EnsureHandle();
            HwndSource.FromHwnd(hwnd).AddHook(Handle);
            if(!demo) {
                tray=new Forms.NotifyIcon { Icon=icon,Text="NitSail",Visible=true };
                tray.MouseClick+=(s,e)=>{ if(e.Button==Forms.MouseButtons.Left) { if(win.IsVisible) win.Hide(); else Show(); } };
                RegisterKeys();
            } else {
                registered[0]=registered[1]=registered[2]=true;
                current=goal=48;lux=286;automatic=true;chinese=!args.Contains("--en");
            }
            Translate();
            if(!args.Contains("--tray") || demo) Show();
            if(demo) {
                if(args.Contains("--settings")) {prefs=true;Layout();}
                win.Dispatcher.BeginInvoke(new Action(Snapshot),DispatcherPriority.ApplicationIdle);
            } else {
                timer.Interval=TimeSpan.FromMilliseconds(150);
                timer.Tick+=Tick;timer.Start();
                Tick(null,EventArgs.Empty);
            }
        }
        void RegisterKeys() {
            uint[] keys={0x4b,0x21,0x22};
            for(int i=0;i<3;i++) if(!registered[i]) registered[i]=RegisterHotKey(hwnd,201+i,0x4003,keys[i]);
        }
        void Show() {
            if(!win.IsVisible) win.Show();
            win.Activate();
            win.UpdateLayout();
            if(win.Top+win.ActualHeight>SystemParameters.WorkArea.Bottom)
                win.Top=Math.Max(SystemParameters.WorkArea.Top,SystemParameters.WorkArea.Bottom-win.ActualHeight);
        }
        void Toggle() { if(win.IsVisible && win.IsActive) win.Hide();else Show(); }
        void Quit() {
            quitting=true;timer.Stop();Disconnect();
            for(int i=0;i<3;i++) if(registered[i]) UnregisterHotKey(hwnd,201+i);
            if(tray!=null) { tray.Visible=false;tray.Dispose(); }
            icon.Dispose();if(settings!=null) settings.Dispose();
            Application.Current.Shutdown();
        }
        IntPtr Handle(IntPtr h,int message,IntPtr w,IntPtr l,ref bool handled) {
            if(demo || quitting) return IntPtr.Zero;
            if((uint)message==ShowMessage) Show();
            if(message==0x312) {
                if(w.ToInt32()==201) Toggle();
                if(w.ToInt32()==202 || w.ToInt32()==203)
                    Manual(goal+(w.ToInt32()==202?5:-5),-1);
            }
            if((message==0x218 && (w.ToInt32()==18 || w.ToInt32()==7)) ||
               (message==0x219 && w.ToInt32()==7)) {
                Disconnect();nextProbe=DateTime.UtcNow.AddSeconds(1);Render();
            }
            return IntPtr.Zero;
        }
        void Translate() {
            Text("LevelText",T("显示器亮度","Brightness"));
            Text("AutoText",T("自动调节亮度","Automatic brightness"));
            Text("ModeTitle",T("亮度预设","Brightness presets"));
            Text("RangeTitle",T("自动调光范围","Automatic range"));
            Text("PresetTitle",T("预设亮度","Preset levels"));
            Text("LoginText",T("登录时启动","Open at login"));
            Text("LangText",T("界面语言","Language"));
            Btn("Lang").Content=chinese?"简体中文  ⇄":"English  ⇄";
            Btn("Edit").Content=T("编辑","Edit");
            Btn("Close").ToolTip=T("隐藏到托盘","Hide in tray");
            Btn("Zoom").ToolTip=T("切换紧凑视图","Toggle compact view");
            Bar.ToolTip=T("手动调节会关闭自动模式","Manual changes turn off automatic mode");
            for(int i=0;i<5;i++) {
                labels[i].Text=(chinese?cn:en)[i];
                if(i>=2) Text(names[i]+"Text",labels[i].Text);
            }
            Text("Keys",registered.All(k=>k)?T("Ctrl + Alt + K  打开面板     ·     Ctrl + Alt + PgUp / PgDn  调光",
                "Ctrl + Alt + K   Panel     ·     Ctrl + Alt + PgUp / PgDn   Brightness"):T("部分快捷键已被其他程序占用","Some keyboard shortcuts are in use"));
            foreach(string key in new[]{"Close","Zoom","Prefs"})
                System.Windows.Automation.AutomationProperties.SetName(Btn(key),(string)Btn(key).ToolTip ?? T("设置","Settings"));
            System.Windows.Automation.AutomationProperties.SetName(Bar,Part<TextBlock>("LevelText").Text);
            System.Windows.Automation.AutomationProperties.SetName(Auto,Part<TextBlock>("AutoText").Text);
            System.Windows.Automation.AutomationProperties.SetName(Part<CheckBox>("Login"),Part<TextBlock>("LoginText").Text);
            for(int i=0;i<5;i++) {
                System.Windows.Automation.AutomationProperties.SetName(controls[i],labels[i].Text);
                if(i>=2) System.Windows.Automation.AutomationProperties.SetName(Btn(names[i]),labels[i].Text);
            }
            if(tray!=null) {
                var old=tray.ContextMenuStrip;
                var menu=new Forms.ContextMenuStrip();
                menu.Items.Add(T("打开控制面板","Show panel"),null,(s,e)=>Show());
                menu.Items.Add(T("重新连接","Reconnect"),null,(s,e)=>{Disconnect();nextProbe=DateTime.MinValue;RegisterKeys();Render();});
                menu.Items.Add(new Forms.ToolStripSeparator());
                menu.Items.Add(T("退出 NitSail","Quit NitSail"),null,(s,e)=>Quit());
                tray.ContextMenuStrip=menu;
                if(old!=null) old.Dispose();
            }
            Layout();
        }
        void Layout() {
            Part<StackPanel>("Main").Visibility=prefs?Visibility.Collapsed:Visibility.Visible;
            Part<StackPanel>("Settings").Visibility=prefs?Visibility.Visible:Visibility.Collapsed;
            foreach(string id in new[]{"Hero","Modes"})
                Part<StackPanel>(id).Visibility=mini?Visibility.Collapsed:Visibility.Visible;
            Btn("Zoom").Content=mini && !prefs?"\uE740":"\uE73F";
            Btn("Prefs").Content=prefs?"\uE73E":"\uE713";
            Btn("Prefs").ToolTip=prefs?T("完成","Done"):T("设置","Settings");
            System.Windows.Automation.AutomationProperties.SetName(Btn("Prefs"),(string)Btn("Prefs").ToolTip);
            Text("Foot",prefs?"NitSail   0.2.0":(registered[0]?T("按 Ctrl + Alt + K 显示或隐藏","Ctrl + Alt + K to show or hide"):T("点击托盘图标显示或隐藏","Click the tray icon to show or hide")));
            Render();
            if(win.IsVisible) Show();
        }
        void Render() {
            updating=true;
            bool ok=current>=0;
            Text("State",ok?T("已连接","Connected"):multiple?T("请仅连接一台","Connect only one"):failed?T("正在重新连接","Reconnecting"):T("等待连接","Waiting for display"));
            Part<System.Windows.Shapes.Ellipse>("Online").Fill=Paint(ok?"#28BC67":"#DA963C");
            Text("Light",lux<0?T("环境光不可用","No light reading"):T("环境光  ","Ambient  ")+Math.Round(lux)+" lux");
            Text("Level",ok?goal+"%":"—");
            Bar.IsEnabled=ok;
            Bar.Value=ok?goal:0;
            Auto.IsChecked=automatic;
            Part<System.Windows.Shapes.Rectangle>("Shade").Opacity=ok?0.34*(1-goal/100.0):0.32;
            Text("Hint",!automatic?T("随环境光线平滑变化","Follows ambient light smoothly"):
                 lux<0?T("等待读数，保持当前亮度","Waiting for light data · holding level"):
                 T("自动范围  ","Range  ")+values[0]+"% – "+values[1]+"%");
            for(int i=0;i<5;i++) {
                controls[i].Value=values[i];
                ((TextBlock)((DockPanel)controls[i].Parent).Children[1]).Text=values[i]+"%";
                if(i<2) continue;
                Text(names[i]+"Value",values[i]+"%");
                Btn(names[i]).IsEnabled=ok;
                Btn(names[i]).Background=Paint(mode==i?"#E4EFFF":"White");
                Btn(names[i]).BorderBrush=Paint(mode==i?"#087AFF":"#10000000");
            }
            if(tray!=null) tray.Text="NitSail  ·  "+(ok?current+"%":Part<TextBlock>("State").Text);
            updating=false;
        }
        void Manual(int n,int preset) {
            if(current<0) return;
            if(automatic) Save("Automatic",0);
            automatic=false;mode=preset;goal=Logic.Clamp(n,0,100);
            revision++;Render();
        }
        void ReleaseSensor() {
            if(sensor!=null) { try {sensor.ReportInterval=0;}catch{} sensor=null; }
            filtered=lux=-1;
        }
        void Disconnect() {
            deviceEpoch++;revision++;
            ReleaseSensor();current=goal=-1;device=null;mode=-1;
            nextSensor=nextRead=nextLux=DateTime.MinValue;
        }
        async void Tick(object sender, EventArgs e) {
            if(busy || quitting) return;
            busy=true;
            var now=DateTime.UtcNow;
            int epoch=deviceEpoch;
            try {
                if(device==null) {
                    if(now<nextProbe) return;
                    multiple=false;
                    nextProbe=now.AddSeconds(3);
                    Display found=null;
                    try {found=await Task.Run(()=>Display.Find());}
                    catch(InvalidOperationException) { multiple=true; }
                    if(epoch!=deviceEpoch) return;
                    if(found==null) {Render();return;}
                    int value=await Task.Run(()=>found.Read());
                    if(epoch!=deviceEpoch) return;
                    device=found;current=goal=value;failed=false;
                    nextRead=now.AddSeconds(3);Render();
                }
                var active=device;
                if(current!=goal && now>=nextWrite) {
                    int n=automatic?Logic.Next(current,goal):goal;
                    await Task.Run(()=>active.WriteRaw(Logic.Raw(n)));
                    if(epoch!=deviceEpoch) return;
                    current=n;nextRead=now.AddSeconds(1);nextWrite=now.AddMilliseconds(100);
                    if(tray!=null) tray.Text="NitSail  ·  "+current+"%";
                }
                if(now>=nextRead && current==goal) {
                    int ticket=revision;
                    var result=await Task.Run(()=>active.Read());
                    if(epoch!=deviceEpoch || ticket!=revision) return;
                    if(Math.Abs(current-result)>1) {
                        current=goal=result;mode=-1;
                        if(automatic) { automatic=false;Save("Automatic",0); }
                        Render();
                    }
                    nextRead=now.AddSeconds(3);
                }
                if(sensor==null && now>=nextSensor) {
                    nextSensor=now.AddSeconds(10);
                    try {
                        var light=await active.Sensor();
                        if(epoch!=deviceEpoch) { if(light!=null) light.ReportInterval=0;return; }
                        sensor=light;
                    } catch { return; }
                }
                if(sensor!=null && now>=nextLux) {
                    nextLux=now.AddSeconds(2);
                    try {
                        var r=sensor.GetCurrentReading();
                        if(r==null || float.IsNaN(r.IlluminanceInLux) || float.IsInfinity(r.IlluminanceInLux)) {
                            lux=filtered=-1;if(automatic) goal=current;
                        } else {
                            lux=r.IlluminanceInLux;
                            filtered=filtered<0?lux:0.75*filtered+0.25*lux;
                            int n=Logic.Curve(filtered,values[0],values[1]);
                            if(automatic) goal=Logic.Target(goal,n,values[0],values[1]);
                        }
                    } catch { ReleaseSensor(); if(automatic) goal=current; }
                    Render();
                }
            } catch {
                if(epoch==deviceEpoch) {failed=true;Disconnect();nextProbe=now.AddSeconds(3);Render();}
            } finally {busy=false;}
        }
        void Snapshot() {
            win.UpdateLayout();
            var image=new RenderTargetBitmap((int)win.ActualWidth*2,(int)win.ActualHeight*2,192,192,PixelFormats.Pbgra32);
            image.Render(win);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var f=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"))) encoder.Save(f);
            Quit();
        }
    }
}
