using System.IO;
using System.Text;
using System.Text.RegularExpressions;

static class Preset {
    static readonly UTF8Encoding Utf=new(false,true);
    static readonly Regex Assignment=new(@"(?m)^(?:\uFEFF)?[ \t]*(?<key>\w+@\d+;\d+;\d+)[ \t]*=[ \t]*(?<v>[\w.]+(?: [\w.]+)*)[ \t]*(?://[^\r\n]*)?\r?$");
    static Dictionary<string,string> Targets(){
        using var reader=new StreamReader(typeof(Preset).Assembly.GetManifestResourceStream("FPS.txt"));
        return reader.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries)
            .Select(s=>s.Trim().Split('=')).ToDictionary(a=>a[0],a=>a[1]);
    }
    public static (byte[] bytes,int count) Merge(byte[] original){
        var text=Utf.GetString(original);
        var targets=Targets();
        var seen=Assignment.Matches(text).GroupBy(m=>m.Groups["key"].Value)
            .Where(g=>targets.ContainsKey(g.Key)&&g.Count()==1).ToDictionary(g=>g.Key,g=>targets[g.Key]);
        if(seen.Count==0||text.Contains('\0'))throw new Exception("No compatible COD26 performance settings found.");
        int count=0;
        var result=Assignment.Replace(text,m=>{
            var v=m.Groups["v"];
            if(!seen.TryGetValue(m.Groups["key"].Value,out var target)||target==v.Value)return m.Value;
            count++;
            return m.Value.Remove(v.Index-m.Index,v.Length).Insert(v.Index-m.Index,target);
        });
        return (Utf.GetBytes(result),count);
    }
    public static int Apply(){
        string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Activision","Call of Duty","Players","s.1.0.cod26.txt");
        if(!File.Exists(path))throw new Exception("Launch COD26 once and exit to create "+path);
        if(Engine.Playing())throw new Exception("Close Call of Duty first.");
        if(new FileInfo(path).Length>4000000)throw new Exception("Unexpected config size.");
        var original=File.ReadAllBytes(path);
        var result=Merge(original);
        if(result.count>0)Config.Save(path,original,result.bytes);
        return result.count;
    }
    public static void Test(){
        string keep="\uFEFFGPUName@0;1;2 = Example GPU\r\nMonitor@0;1;3 = Screen A\r\nVolume@0;1;4 = 0.250000\r\nSoundOutputDevice@0;1;5 = USB\r\nDLSSModelUI@0;1;6 = CNN\r\n";
        var targets=Targets();
        string rows(bool before)=>string.Concat(targets.Select(t=>t.Key+" = "+(before?"Test":t.Value)+" // keep\r\n"));
        var result=Merge(Utf.GetBytes(keep+rows(true)));
        if(result.count!=45||Utf.GetString(result.bytes)!=keep+rows(false)||Merge(result.bytes).count!=0)
            throw new Exception("FPS preservation test failed");
        var dup="CapFps@0;57752;20945 = true\n";
        if(Merge(Utf.GetBytes(dup+dup+rows(false))).count!=0)throw new Exception("Duplicate key test failed");
    }
}
