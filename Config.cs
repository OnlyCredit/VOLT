using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text.Json;

record Config(string FileName,byte[] Original,string AppliedHash){
    public static string Backup=>Path.Combine(Engine.Dir,"graphics.json");
    public static bool Active=>File.Exists(Backup);
    public static readonly string[] Names={"DepthOfField","EnableVelocityBasedBlur","ScreenSpaceShadowQuality","ShadowQuality","Tessellation","VolumetricQuality","WeatherGridVolumesQuality"};
    static string Hash(byte[] b)=>Convert.ToHexString(SHA256.HashData(b));
    static readonly UTF8Encoding Utf=new(false,true);
    public static (byte[] data,List<string> edits) Patch(byte[] bytes,int profile,bool dlss=false){
        string text=Utf.GetString(bytes);
        if(text.Contains('\0'))throw new Exception("Unsupported encoding.");
        List<string> edits=new();
        string[] targets={"false","false","Off",profile==2?"Medium":profile==1?"Low":"Very_Low","0_Off","QUALITY_LOW","Off"};
        for(int i=0;i<Names.Length;i++){
            var pattern=@"(?m)^[ \t]*"+Names[i]+"""(?:@\d+;\d+;\d+|:\d+\.\d+)[ \t]*=[ \t]*(?<q>"?)(?<value>\w+)\k<q>[ \t]*(?://[^\r\n]*)?\r?$""";
            var matches=Regex.Matches(text,pattern);
            if(matches.Count!=1)continue;
            var m=matches[0];var v=m.Groups["value"];var target=targets[i];
            if(v.Value==target)continue;
            if(i<2){if(v.Value!="true")continue;}
            else if(!Regex.IsMatch(m.Value,@"// one of .*\b"+target+@"\b"))continue;
            edits.Add(Names[i]+"    "+v.Value+" → "+target);
            text=text.Remove(v.Index,v.Length).Insert(v.Index,target);
        }
        if(dlss){
            if(!Regex.IsMatch(text,@"(?m)^AATechniquePreferredMP@0;[\d;]+ = DLSS\b"))
                throw new Exception("Select DLSS in the game first, then close it and retry.");
            foreach(var (name,target) in new[]{("DLSSPerfModeMP","Maximum Performance"),("DLSSModelUI","TRANSFORMER")}){
                var matches=Regex.Matches(text,@"(?m)^"+name+@"@0;\d+;\d+ = (?<value>[a-zA-Z ]+?)\s*// one of [^\r\n]*");
                if(matches.Count!=1||!matches[0].Value.Split("//")[1].Contains(target))
                    throw new Exception("Unsupported DLSS fields. Turn off the DLSS option and retry.");
                var v=matches[0].Groups["value"];
                if(v.Value==target)continue;
                edits.Add(name+"    "+v.Value+" → "+target);
                text=text.Remove(v.Index,v.Length).Insert(v.Index,target);
            }
        }
        return (Utf.GetBytes(text),edits);
    }
    static void Replace(string path,byte[] expected,byte[] data){
        if(Engine.Playing())throw new Exception("Close Call of Duty first.");
        if(!Regex.IsMatch(Path.GetFileName(path),@"^(options\.[\w.]+\.cst|s\.[\w.]+\.txt[01]?)$",RegexOptions.IgnoreCase))
            throw new Exception("Select an options.*.cst or s.*.txt / txt0 / txt1 file.");
        if((File.GetAttributes(path)&FileAttributes.ReadOnly)!=0||new FileInfo(path).LinkTarget!=null)
            throw new Exception("Read-only or linked file. Use a local writable copy.");
        var temp=path+"."+Guid.NewGuid()+".tmp";
        try{
            File.WriteAllBytes(temp,data);
            if(!File.ReadAllBytes(path).SequenceEqual(expected))throw new Exception("File changed since preview. Reopen it.");
            File.Replace(temp,path,null);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public static void Save(string path,byte[] original,byte[] data){
        Directory.CreateDirectory(Engine.Dir);
        using(var stream=new FileStream(Backup,FileMode.CreateNew,FileAccess.Write)){
            JsonSerializer.Serialize(stream,new Config(path,original,Hash(data)));stream.Flush(true);
        }
        Replace(path,original,data);
    }
    public static void Undo(){
        var saved=JsonSerializer.Deserialize<Config>(File.ReadAllText(Backup));
        var now=File.ReadAllBytes(saved.FileName);
        if(!now.SequenceEqual(saved.Original)){
            if(Hash(now)!=saved.AppliedHash)throw new Exception("The game or sync service changed this file. Automatic restore stopped to protect newer settings. Backup retained in "+Backup);
            Replace(saved.FileName,now,saved.Original);
        }
        File.Delete(Backup);
    }
    public static void Test(){
        var sample=Utf.GetBytes("AATechniquePreferredMP@0;1;2 = DLSS\nDLSSPerfModeMP@0;1;2 = Maximum Quality // one of Maximum Performance, Maximum Quality\nDLSSModelUI@0;1;2 = CNN // one of CNN, TRANSFORMER");
        if(Patch(sample,0,true).edits.Count!=2)throw new Exception("DLSS test failed");
        var dir=Engine.Dir;
        Engine.Dir=Directory.CreateTempSubdirectory().FullName;
        try{
            var bytes=Utf.GetBytes("DepthOfField:0.0 = \"true\"\r\nShadowQuality@0;1;2 = High // one of Very_Low, Low, High\r\nOther=keep");
            var r=Patch(bytes,0);
            if(r.edits.Count!=2||!Utf.GetString(r.data).EndsWith("Other=keep")||Patch(r.data,0).edits.Count!=0)throw new Exception("Patch failed");
            if(!Engine.Playing()){
                var path=Path.Combine(Engine.Dir,"s.1.0.cod26.txt");
                File.WriteAllBytes(path,bytes);Save(path,bytes,r.data);Undo();
                if(!File.ReadAllBytes(path).SequenceEqual(bytes))throw new Exception("Undo failed");
                File.Delete(path);
            }
            Directory.Delete(Engine.Dir);
        }finally{Engine.Dir=dir;}
    }
}
