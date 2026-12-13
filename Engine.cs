using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

record Change(string Id,string Before,string After);
class Engine {
    public const string High="8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    public static readonly Dictionary<string,(string Key,string Value,string Target)> Keys=new(){
        ["Windows Game Mode"]=(@"Software\Microsoft\GameBar","AutoGameModeEnabled","1"),
        ["Disable game capture"]=(@"Software\Microsoft\Windows\CurrentVersion\GameDVR","AppCaptureEnabled","0")
    };
    public const string Power="High performance power plan";
    public static string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OnlyCredit","VOLT");
    public static string Backup=>Path.Combine(Dir,"restore.json");
    public static bool Active=>File.Exists(Backup);
    public static string Plan(string args){
        using var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"powercfg.exe"),args){
            UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true});
        var s=p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if(p.ExitCode!=0)throw new Exception("Power plan unavailable. Check Windows Power Options.");
        return s;
    }
    static Dictionary<string,string> simulated;
    public static void TestRestore(){
        var original=Dir;
        Dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        var id=Keys.Keys.First();
        simulated=new(){{id,"default"}};
        try{
            Apply(Preview(new[]{id}));
            if(!Active||Read(id)!="1")throw new Exception("Backup failed");
            simulated[id]="0";
            try{Restore();}catch(Exception) when(Active&&Read(id)=="0"){}
            if(!Active||Read(id)!="0")throw new Exception("Conflict protection failed");
            simulated[id]="1";
            Restore();
            if(Active||Read(id)!="default")throw new Exception("Restore failed");
            Directory.Delete(Dir);
        }finally{simulated=null;Dir=original;}
    }
    public static string Read(string id){
        if(simulated!=null)return simulated[id];
        if(id==Power)return Guid.Parse(Regex.Match(Plan("/getactivescheme"),@"[\da-fA-F-]{36}").Value).ToString();
        var k=Keys[id];
        using var key=Registry.CurrentUser.OpenSubKey(k.Key);
        var v=key?.GetValue(k.Value);
        return v==null?"default":v is int n?n.ToString():throw new Exception("Unexpected value type for "+id);
    }
    public static void Write(string id,string value){
        if(simulated!=null){simulated[id]=value;return;}
        if(id==Power)Plan("/setactive "+Guid.Parse(value));
        else{
            var k=Keys[id];
            using var key=Registry.CurrentUser.CreateSubKey(k.Key);
            if(value=="default")key.DeleteValue(k.Value,false);
            else key.SetValue(k.Value,int.Parse(value),RegistryValueKind.DWord);
        }
        if(Read(id)!=value)throw new Exception("Windows did not accept "+id);
    }
    public static List<Change> Preview(IEnumerable<string> ids)=>ids.Select(id=>new Change(id,Read(id),id==Power?High:Keys[id].Target)).Where(c=>c.Before!=c.After).ToList();
    public static void Apply(List<Change> changes){
        if(changes.Count==0||Active)throw new Exception("Check the current session first.");
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Backup+".tmp",JsonSerializer.Serialize(changes));
        File.Move(Backup+".tmp",Backup);
        try{
            foreach(var c in changes){
                if(Read(c.Id)!=c.Before)throw new Exception("Settings changed during review.");
                Write(c.Id,c.After);
            }
        }catch{Restore();throw;}
    }
    public static List<Change> Saved()=>JsonSerializer.Deserialize<List<Change>>(File.ReadAllText(Backup));
    public static void Restore(){
        if(!Active)return;
        List<string> errors=new();
        foreach(var c in Saved().AsEnumerable().Reverse()){
            try{
                var current=Read(c.Id);
                if(current==c.After)Write(c.Id,c.Before);
                else if(current!=c.Before)errors.Add(c.Id+" changed outside VOLT. Left untouched.");
            }catch(Exception e){errors.Add(e.Message);}
        }
        if(errors.Count>0)throw new Exception(string.Join("\n",errors)+"\nBackup retained at "+Backup);
        File.Delete(Backup);
    }
    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx([In,Out] ulong[] data);
    long lastIdle,lastTotal;
    public double Ram,Total,Cpu=-1;
    public void Sample(){
        ulong[] m=new ulong[8];m[0]=64;
        if(GlobalMemoryStatusEx(m)){Total=m[1]/1073741824d;Ram=100d*(1-m[2]/(double)m[1]);}
        if(GetSystemTimes(out long i,out long k,out long u)){
            if(lastTotal>0&&k+u>lastTotal)Cpu=Math.Clamp(100d*(1-(i-lastIdle)/(double)(k+u-lastTotal)),0,100);
            lastIdle=i;lastTotal=k+u;
        }
    }
    public static (string,int) Video(){
        dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator")); dynamic w=locator.ConnectServer(".",@"root\cimv2");
        List<string> cards=new();int hz=0;
        foreach(dynamic row in w.ExecQuery("SELECT Name,CurrentRefreshRate FROM Win32_VideoController")){
            cards.Add((string)row.Name);
            int h=Convert.ToInt32(row.CurrentRefreshRate);
            if(h>1&&h<2000)hz=Math.Max(hz,h);
        }
        return (string.Join("  /  ",cards),hz);
    }
    public static double Graphics(){
        dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator")); dynamic w=locator.ConnectServer(".",@"root\cimv2");
        Dictionary<string,double> sums=new();
        foreach(dynamic row in w.ExecQuery("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine WHERE Name LIKE '%engtype_3D'")){
            string key=Regex.Replace((string)row.Name,@"^pid_\d+_","");
            sums[key]=sums.GetValueOrDefault(key)+Convert.ToDouble(row.UtilizationPercentage);
        }
        return Math.Min(100,sums.Values.DefaultIfEmpty(-1).Max());
    }
    public static bool Playing(){
        var list=Process.GetProcessesByName("cod");
        foreach(var p in list)p.Dispose();
        return list.Length>0;
    }
    public static (double avg,double low) Frames(IEnumerable<double> source){
        var a=source.Where(x=>double.IsFinite(x)&&x>0).OrderDescending().ToArray();
        if(a.Length<100)throw new Exception("At least 100 valid frame times are required.");
        return (1000/a.Average(),1000/a.Take((int)Math.Ceiling(a.Length*.01)).Average());
    }
}

