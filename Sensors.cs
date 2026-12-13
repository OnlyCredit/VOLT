using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;

sealed class Sensors:IDisposable {
    const string Lib="nvml.dll";
    [StructLayout(LayoutKind.Sequential)] struct Util {public uint gpu,memory;}
    [StructLayout(LayoutKind.Sequential)] struct Memory {public ulong total,free,used;}
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlInit_v2();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlShutdown();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr device);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetTemperature(IntPtr d,uint sensor,out uint value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetFanSpeed(IntPtr d,out uint value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetPowerUsage(IntPtr d,out uint value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetClockInfo(IntPtr d,uint kind,out uint value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetUtilizationRates(IntPtr d,out Util value);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32),DllImport(Lib)] static extern int nvmlDeviceGetMemoryInfo(IntPtr d,out Memory value);
    IntPtr device;
    bool initialized,attempted,closed;
    bool checkCpu=true;
    public static readonly string[] Labels={"CPU load","RAM used","GPU load","GPU temp","CPU temp","GPU power","Fan target","GPU clock","VRAM used"};
    public static readonly string[] Units={"%","%","%"," °C"," °C"," W","%"," MHz"," GiB"};
    public static string Format(double n,int i)=>n<0?"—":n.ToString(i==8?"0.00":"0.#")+Units[i];
    public void RetryCpu()=>checkCpu=true;
    double CpuTemp(){
        if(!checkCpu)return -1;
        try{
            dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator"));
            dynamic provider=locator.ConnectServer(".",@"root\LibreHardwareMonitor");
            double max=-1;
            foreach(dynamic row in provider.ExecQuery("SELECT Identifier,Value FROM Sensor WHERE SensorType='Temperature'")){
                string id=row.Identifier;
                if(!id.Contains("cpu",StringComparison.OrdinalIgnoreCase)||row.Value==null)continue;
                double n=Convert.ToDouble(row.Value);
                if(n>0&&n<150)max=Math.Max(max,n);
            }
            return max;
        }catch{checkCpu=false;return -1;}
    }
    public double[] Read(double cpu,double ram,bool full){
        double[] a={cpu,ram,-1,-1,-1,-1,-1,-1,-1};
        lock(this){
            if(closed)return a;
            try{
                if(!attempted){
                    attempted=true;
                    if(initialized=nvmlInit_v2()==0){
                        if(nvmlDeviceGetHandleByIndex_v2(0,out device)!=0)device=IntPtr.Zero;
                    }
                }
                if(device!=IntPtr.Zero){
                    if(nvmlDeviceGetUtilizationRates(device,out var u)==0)a[2]=u.gpu;
                    if(nvmlDeviceGetTemperature(device,0,out var t)==0)a[3]=t;
                    if(full){
                        if(nvmlDeviceGetPowerUsage(device,out var p)==0)a[5]=p/1000d;
                        if(nvmlDeviceGetFanSpeed(device,out var f)==0)a[6]=f;
                        if(nvmlDeviceGetClockInfo(device,0,out var c)==0)a[7]=c;
                        if(nvmlDeviceGetMemoryInfo(device,out var m)==0)a[8]=m.used/1073741824d;
                    }
                }
            }catch(Exception){}
        }
        if(full)a[4]=CpuTemp();
        if(a[2]<0)try{a[2]=Engine.Graphics();}catch{}
        return a;
    }
    public void Dispose(){
        lock(this){if(initialized&&!closed)nvmlShutdown();closed=true;}
    }
    public static double Stat(IEnumerable<double[]> samples,int i,bool peak){
        var values=samples.Select(a=>a[i]).Where(x=>x>=0).DefaultIfEmpty(-1);
        return peak?values.Max():values.Average();
    }
    public static void Test(){
        double[][] rows={new double[]{-1,-1},new double[]{0,-1},new double[]{50,-1}};
        if(Stat(rows,0,false)!=25||Stat(rows,0,true)!=50||Stat(rows,1,false)!=-1)
            throw new Exception("Sensor statistics failed.");
    }
}
