using System.Diagnostics;
using System.Windows.Controls;
using System.IO;
using System.Globalization;

partial class Volt {
    readonly Sensors sensors=new();
    readonly Stopwatch clock=new();
    readonly List<double[]> readings=new();
    double[] latest;
    int generation;
    void StartCheck(){
        readings.Clear();generation++;sensors.RetryCpu();clock.Restart();Render(6);
    }
    void FinishCheck(){
        clock.Stop();generation++;if(page==6)Render();
    }
    async Task Poll(){
        if(busy)return;
        int id=generation;
        bool collect=clock.IsRunning;
        double cpuNow=pc.Cpu,ramNow=pc.Ram;
        busy=true;
        try{
            var sample=await Task.Run(()=>sensors.Read(cpuNow,ramNow,collect||page==6));
            latest=sample;gpu=sample[2];
            if(collect&&clock.IsRunning&&id==generation)readings.Add(sample);
        }finally{busy=false;}
    }
    void CheckPage(){
        var heading=T("",20,White,true);
        var progress=new ProgressBar{Height=5,Maximum=60,Foreground=B(Cyan),Background=B("#343449")};
        var start=Btn(clock.IsRunning?"Stop & summarize":"Start 60-second check",()=>{
            if(clock.IsRunning)FinishCheck();else StartCheck();
        },true);
        var export=Btn("Save report",()=>{
            if(readings.Count==0){Alert("Run a check first.");return;}
            var picker=new Microsoft.Win32.SaveFileDialog{Filter="CSV report|*.csv",FileName=$"VOLT-{DateTime.Now:yyyyMMdd-HHmmss}.csv"};
            if(picker.ShowDialog()!=true)return;
            using var w=new StreamWriter(picker.FileName,false,System.Text.Encoding.UTF8);
            w.WriteLine("Metric,Unit,Average,Peak,Samples");
            for(int i=0;i<Sensors.Labels.Length;i++){
                string Value(bool peak){
                    var v=Sensors.Stat(readings,i,peak);
                    return v<0?"":v.ToString("0.00",CultureInfo.InvariantCulture);
                }
                w.WriteLine($"{Sensors.Labels[i]},{Sensors.Units[i].Trim()},{Value(false)},{Value(true)},{readings.Count(a=>a[i]>=0)}");
            }
        });
        body.Children.Add(Card(Stack(heading,T("Play normally or stay idle. VOLT samples every two seconds without generating a test workload.",14,Muted),
            progress,Row(start,export))));
        var box=Stack(Row(T("SENSOR",12,Muted,true),T("LIVE",12,Cyan,true),T("RUN AVG",12,Muted,true),T("RUN PEAK",12,Purple,true)));
        for(int j=0;j<Sensors.Labels.Length;j++){
            int i=j;
            var now=T("",15,Cyan,true);var avg=T("",15);var peak=T("",15,Purple);
            box.Children.Add(Row(T(Sensors.Labels[i],15),now,avg,peak));
            void Draw(){
                now.Text=Sensors.Format(latest?[i]??-1,i);
                avg.Text=Sensors.Format(Sensors.Stat(readings,i,false),i);
                peak.Text=Sensors.Format(Sensors.Stat(readings,i,true),i);
            }
            refresh.Add(Draw);Draw();
        }
        void Status(){
            var seconds=Math.Min(60,(int)clock.Elapsed.TotalSeconds);
            heading.Text=clock.IsRunning?$"Recording   /   {60-seconds}s left":readings.Count>0?$"Run summary   /   {seconds}s   •   {readings.Count} samples":"Lightweight performance check";
            progress.Value=seconds;export.IsEnabled=readings.Count>0&&!clock.IsRunning;
        }
        refresh.Add(Status);Status();
        body.Children.Add(Card(box));
        body.Children.Add(T("A dash means unavailable. CPU temperature uses the hottest CPU sensor exposed by a running Libre Hardware Monitor WMI provider. NVIDIA readings use adapter 0. GPU load falls back to Windows 3D activity.",13,Muted));
        body.Children.Add(T("Save before starting another run. For FPS and 1% lows, import frame times under Benchmarks.",13,Muted));
    }
}
