using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Windows.Devices.Enumeration;
using Windows.Devices.Sensors;
using System.Threading.Tasks;

namespace LumaDock {
    // See the hardware notes in README. Only Studio Display interface 07
    // supports this packet. Never select a monitor by enumeration order.
    internal sealed class Display {
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
        static extern int CM_Get_Device_Interface_List_SizeW(out uint n,ref Guid g,string id,uint flags);
        [DllImport("cfgmgr32.dll", CharSet=CharSet.Unicode)]
        static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,[Out] char[] data,uint n,uint flags);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
        [DllImport("hid.dll")] static extern bool HidD_GetFeature(SafeFileHandle h,[In,Out] byte[] data,int size);
        [DllImport("hid.dll")] static extern bool HidD_SetFeature(SafeFileHandle h,byte[] data,int size);
        public static bool Matches(string id, string mi) {
            string s=id.ToLowerInvariant();
            return new[]{"1114","1118"}.Any(p=>s.Contains("hid#vid_05ac&pid_"+p+"&mi_"+mi+"#"));
        }
        readonly string path;
        Display(string p) { path=p; }
        public static Display Find() {
            Guid guid;
            uint count;
            HidD_GetHidGuid(out guid);
            if(CM_Get_Device_Interface_List_SizeW(out count,ref guid,null,0)!=0 || count<2) return null;
            var list=new char[count];
            if(CM_Get_Device_Interface_ListW(ref guid,null,list,count,0)!=0) return null;
            string[] paths=new string(list).Split('\0').Where(p=>Matches(p,"07")).ToArray();
            if(paths.Length>1) throw new InvalidOperationException("Multiple displays");
            return paths.Length==0?null:new Display(paths[0]);
        }
        SafeFileHandle Open() {
            var h=CreateFile(path,0xc0000000,3,IntPtr.Zero,3,0,IntPtr.Zero);
            if(h.IsInvalid) { h.Dispose(); throw new IOException("HID open"); }
            return h;
        }
        public int ReadRaw() {
            var data=new byte[7]; data[0]=1;
            using(var h=Open()) {
                if(!HidD_GetFeature(h,data,data.Length) || data[0]!=1) throw new IOException("HID read");
            }
            int raw=BitConverter.ToInt32(data,1);
            if(raw<400 || raw>60000) throw new IOException("Unexpected report");
            return raw;
        }
        public int Read() { return Logic.Percent(ReadRaw()); }
        public void WriteRaw(int raw) {
            if(raw<400 || raw>60000) throw new ArgumentOutOfRangeException("raw");
            var data=new byte[7]; data[0]=1;
            BitConverter.GetBytes(raw).CopyTo(data,1);
            using(var h=Open()) {
                if(!HidD_SetFeature(h,data,data.Length)) throw new IOException("HID write");
            }
        }
        public async Task<LightSensor> Sensor() {
            var sensors=await System.WindowsRuntimeSystemExtensions.AsTask<DeviceInformationCollection>(DeviceInformation.FindAllAsync(LightSensor.GetDeviceSelector()));
            var matches=sensors.Where(d=>Matches(d.Id,"08")).ToArray();
            if(matches.Length!=1) return null;
            var light=await System.WindowsRuntimeSystemExtensions.AsTask<LightSensor>(LightSensor.FromIdAsync(matches[0].Id));
            if(light!=null) light.ReportInterval=Math.Max(1000u,light.MinimumReportInterval);
            return light;
        }
    }
}

