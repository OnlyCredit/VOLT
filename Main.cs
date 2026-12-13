using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.IO;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Globalization;
using Microsoft.Win32;
using static Engine;
using Path=System.IO.Path;

partial class Volt:Window {
    const string Cyan="#50E9D3",Purple="#B498FF",White="#F6F6FF",Muted="#ACACC5",PanelBg="#191A29";
    static SolidColorBrush B(string c)=>new((Color)ColorConverter.ConvertFromString(c));
    static TextBlock T(string s,double size=14,string color=White,bool bold=false)=>new(){
        Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,5),VerticalAlignment=VerticalAlignment.Center};
    static StackPanel Stack(params UIElement[] items){
        var p=new StackPanel();foreach(var x in items)p.Children.Add(x);return p;
    }
    static Grid Row(params UIElement[] items){
        Grid g=new();
        foreach(var x in items){
            g.ColumnDefinitions.Add(new());
            Grid.SetColumn(x,g.Children.Count);g.Children.Add(x);
        }return g;
    }
    static Border Card(UIElement x,int pad=20)=>new(){Child=x,Padding=new Thickness(pad),CornerRadius=new(15),
        Background=B(PanelBg),BorderBrush=B("#2C2D41"),BorderThickness=new(1),Margin=new(0,0,12,14)};
    static Button Btn(string s,Action run,bool hot=false){
        var b=new Button{Content=s,Padding=new Thickness(15,11,15,11),Background=B(hot?"#A98AFF":"#2C2C43"),
            Foreground=B(hot?"#100A20":White),FontWeight=FontWeights.SemiBold,FontSize=14,
            Cursor=System.Windows.Input.Cursors.Hand,Margin=new Thickness(0,4,8,4),MinHeight=42};
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
        border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
        border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(PaddingProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
        content.SetValue(HorizontalAlignmentProperty,new TemplateBindingExtension(HorizontalContentAlignmentProperty));
        border.AppendChild(content);b.Template=new ControlTemplate(typeof(Button)){VisualTree=border};
        b.MouseEnter+=(_,_)=>b.Opacity=.78;b.MouseLeave+=(_,_)=>b.Opacity=1;
        b.Click+=(_,_)=>{try{run();}catch(Exception e){Alert(e.Message);}};
        return b;
    }
    static void Alert(string s)=>MessageBox.Show(s,"VOLT");
    static void Open(string s)=>Process.Start(new ProcessStartInfo(s){UseShellExecute=true});
    readonly Engine pc=new();
    readonly StackPanel body=Stack(),nav=Stack();
    readonly TextBlock state=T("",13,Cyan,true),live=T("",13,Muted),note=T("",14,Cyan);
    readonly string[] pages={"Overview","Session","Graphics","Network","Benchmarks","Recovery","Quick check"};
    readonly string[] icons={"\uE80F","\uE945","\uE7F4","\uE968","\uE9D2","\uE777","\uE9D9"};
    readonly string[] profiles={"Competitive","Warzone","Balanced","Low memory"};
    int page,profile,hz,tick;
    bool seen,busy,testing,capture,power,mode=true,auto=true;
    double gpu=-1;
    string video="Scanning display adapters…",network="Ready for a 12-packet test.",host="1.1.1.1";
    readonly string cpu=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0")?.GetValue("ProcessorNameString")?.ToString()?.Trim()??"Unknown processor";
    readonly List<(double cpu,double gpu,double ram)> samples=new();
    readonly List<Action> refresh=new();
    readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    static string History=>Path.Combine(Dir,"benchmarks.csv");
    static string Pct(double n)=>n<0?"—":$"{n:0}%";
    public Volt(){
        Title="VOLT   /   Call of Duty Performance Studio";Width=1120;Height=790;MinWidth=930;MinHeight=660;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B("#0E0F19");FontFamily=new("Segoe UI");
        UseLayoutRounding=true;
        Grid root=new();Content=root;
        root.ColumnDefinitions.Add(new(){Width=new GridLength(208)});root.ColumnDefinitions.Add(new());
        DockPanel rail=new(){Background=B("#141521"),LastChildFill=true};
        root.Children.Add(rail);
        var foot=Stack(T("●   LOCAL ONLY",11,Cyan,true),T("VOLT   /   v0.3.0",12,Muted));
        foot.Margin=new(26,10,0,24);DockPanel.SetDock(foot,Dock.Bottom);rail.Children.Add(foot);
        nav.Margin=new(16,28,8,0);rail.Children.Add(nav);
        var right=new DockPanel{Margin=new(30,23,15,10)};Grid.SetColumn(right,1);root.Children.Add(right);
        var header=Row(T("CALL OF DUTY    /    WINDOWS",12,Muted,true),live,state);
        state.HorizontalAlignment=HorizontalAlignment.Right;live.HorizontalAlignment=HorizontalAlignment.Center;
        header.Margin=new(0,0,16,17);DockPanel.SetDock(header,Dock.Top);right.Children.Add(header);
        scroll.Content=body;right.Children.Add(scroll);
        pc.Sample();if(pc.Total<15)profile=3;
        Render();
        Loaded+=async(_,_)=>{
            try{(video,hz)=await Task.Run(Video);}catch{video="Display information unavailable";}
            if(!demo&&(page==0||page==2))Render();
        };
        DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=async(_,_)=>{
            pc.Sample();Update();
            if(clock.IsRunning&&clock.Elapsed.TotalSeconds>=60)FinishCheck();
            if(++tick%2==0)await Poll();
        };timer.Start();
        Closed+=(_,_)=>{timer.Stop();sensors.Dispose();};
        Closing+=(_,e)=>{
            if(Active&&owned)try{Restore();}catch(Exception ex){e.Cancel=MessageBox.Show(ex.Message+"\nExit with backup retained?","VOLT",MessageBoxButton.YesNo)!=MessageBoxResult.Yes;}
        };
    }
    bool owned,demo,dlss;
    void Update(){
        bool playing=Playing();
        if(owned&&auto&&Active&&seen&&!playing){
            seen=false;try{Restore();owned=false;Render();Alert("Call of Duty closed. Previous settings restored.");}
            catch(Exception e){auto=false;Alert(e.Message);}
        }
        if(owned&&playing)seen=true;
        state.Text=Active?(owned?"●   SESSION ACTIVE":"●   BACKUP FOUND"):"●   STANDBY";
        live.Text=clock.IsRunning?$"Recording   /   {(int)clock.Elapsed.TotalSeconds}s":latest?[3]>=0?$"GPU  {latest[3]:0} °C    /    CPU  {Pct(pc.Cpu)}":playing?"cod.exe running":$"CPU  {Pct(pc.Cpu)}     RAM  {Pct(pc.Ram)}";
        samples.Add((pc.Cpu,gpu,pc.Ram));if(samples.Count>60)samples.RemoveAt(0);
        foreach(var f in refresh)f();
    }
    void Render(int? next=null){
        if(next.HasValue)page=next.Value;
        refresh.Clear();body.Children.Clear();nav.Children.Clear();scroll.ScrollToTop();
        var mark=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,2 L10,2 17,18 12,29 Z M23,2 L36,2 16,33 20,16 15,16 Z"),
            Fill=new LinearGradientBrush(B(Cyan).Color,B(Purple).Color,0),Margin=new(8,6,10,0)};
        var logo=new StackPanel{Orientation=Orientation.Horizontal,Margin=new(0,0,0,38)};
        logo.Children.Add(mark);logo.Children.Add(T("VOLT",27,White,true));nav.Children.Add(logo);
        for(int i=0;i<pages.Length;i++){
            int j=i;var b=Btn("",()=>Render(j));var line=new StackPanel{Orientation=Orientation.Horizontal};
            var icon=T(icons[i],17,i==page?Purple:Muted);icon.FontFamily=new("Segoe MDL2 Assets");icon.Width=30;
            line.Children.Add(icon);line.Children.Add(T(pages[i],14,i==page?White:Muted,true));
            b.Content=line;b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Background=B(i==page?"#30274B":"#141521");nav.Children.Add(b);
        }
        body.Children.Add(T(pages[page],30,White,true));
        body.Children.Add(new Border{Height=14});
        switch(page){case 0:Home();break;case 1:Session();break;case 2:GraphicsPage();break;case 3:Network();break;case 4:Bench();break;case 5:Recovery();break;case 6:CheckPage();break;}
        state.Text=Active?(owned?"●   SESSION ACTIVE":"●   BACKUP FOUND"):"●   STANDBY";
    }
    Border Meter(string title,string color,Func<(double cpu,double gpu,double ram),double> pick){
        var value=T("—",29,White,true);var graph=new Polyline{Stroke=B(color),StrokeThickness=2};
        var canvas=new Canvas{Height=48,ClipToBounds=true};canvas.Children.Add(graph);
        for(int i=0;i<3;i++){var l=new Border{Height=1,Background=B("#33344A"),Width=400};Canvas.SetTop(l,i*22+1);canvas.Children.Insert(0,l);}
        void Draw(){
            if(samples.Count==0)return;
            value.Text=Pct(pick(samples.Last()));graph.Points.Clear();int i=60-samples.Count;
            foreach(var sample in samples){var n=pick(sample);if(n>=0)graph.Points.Add(new Point(canvas.ActualWidth*i/59,46-.44*n));i++;}
        }
        refresh.Add(Draw);Draw();return Card(Stack(T(title,12,color,true),value,canvas),16);
    }
    void Home(){
        var hero=new Grid{ClipToBounds=true};
        var art=new Canvas{Opacity=.82,IsHitTestVisible=false};
        hero.Children.Add(art);
        art.SizeChanged+=(_,_)=>{
            art.Children.Clear();double w=art.ActualWidth;
            for(int j=0;j<29;j++){
                var p=new Polyline{Stroke=B(j<16?"#AC84FF":Cyan),Opacity=.88-j*.018,StrokeThickness=1.2};
                for(int i=0;i<=200;i++){
                    double x=i/200d,y=90+j*2.6-65*Math.Sin(x*5+j*.055)*Math.Sin(x*3.14)-17*Math.Cos(x*13+j*.09);
                    p.Points.Add(new(w*(.48+x*.55),y));
                }art.Children.Add(p);
            }
        };
        var action=Btn(Active?"Review backup   →":"Review session   →",()=>Render(Active?5:1),true);
        action.HorizontalAlignment=HorizontalAlignment.Left;
        hero.Children.Add(Stack(T("PROFILE    /    0"+(profile+1),11,Cyan,true),T(profiles[profile],29,White,true),
            T(Active?"Original settings saved locally.":"Tune Windows for your next match.",14,Muted),action));
        var banner=Card(hero,24);banner.Background=new LinearGradientBrush(B("#211B3D").Color,B("#37236B").Color,0);
        body.Children.Add(banner);
        PresetCard();
        body.Children.Add(Row(Meter("CPU   /   LOAD",Purple,x=>x.cpu),Meter("GPU   /   LOAD",Cyan,x=>x.gpu),Meter("RAM   /   IN USE","#F6BB80",x=>x.ram)));
        var advice=T("",14,Muted);void Analyze(){
            var a=samples.TakeLast(15).ToList();
            advice.Text=a.Count<5?"Collecting system load…":a.Average(x=>x.ram)>88?"Memory pressure is high. Close unused apps before testing.":a.Average(x=>x.gpu)>93?"3D load is high. Test a lower render resolution.":a.Average(x=>x.cpu)>85?"CPU load is high. Try a frame cap and check background tasks.":"No sustained high load detected. Compare results during a match.";
        }refresh.Add(Analyze);Analyze();
        body.Children.Add(Row(Card(Stack(T("Hardware",18,White,true),T(demo?"Example 8-core processor":cpu),T(video,14,Muted),T($"{(demo?32:pc.Total):0.#} GB RAM    /    "+(hz>0?hz+" Hz":"Refresh unknown"),13,Cyan))),
            Card(Stack(T("Load analysis",18,White,true),advice,Btn("Graphics guide   →",()=>Render(2))))));
        body.Children.Add(T("System-wide readings  •  Last 60 samples  •  A dash means the sensor is unavailable.",12,Muted));
    }
    void Profiles(){
        body.Children.Add(Row(profiles.Select((s,i)=>Btn(s,()=>{profile=i;Render();},profile==i)).ToArray()));
        body.Children.Add(T("Profiles tailor graphics settings. Windows options are independent.",13,Muted));
    }
    CheckBox Option(string name,bool initial,Action<bool> set){
        var c=new CheckBox{Content=name,IsChecked=initial,Foreground=B(White),FontSize=15,Margin=new(0,12,0,2)};
        c.Click+=(_,_)=>set(c.IsChecked==true);return c;
    }
    void Session(){
        if(Active){Recovery();return;}
        Profiles();
        string plan;bool supported;
        try{plan=Plan("/getactivescheme").Trim();supported=Plan("/list").Contains(High,StringComparison.OrdinalIgnoreCase);}
        catch{plan="Power plan unavailable";supported=false;}
        var pow=Option(Power,power,v=>power=v);pow.IsEnabled=supported;
        body.Children.Add(Card(Stack(T("Windows options",18,White,true),
            Option("Enable Windows Game Mode",mode,v=>mode=v),T("Let Windows prioritize gaming workloads.",13,Muted),
            Option("Disable Windows game capture",capture,v=>capture=v),T("Windows recording may be unavailable during this session.",13,Muted),
            pow,T(supported?"May increase heat and battery use. Replaces the plan below until restored.":"High performance is unavailable.",13,Muted),
            T(plan,12,Purple),Option("Restore when cod.exe exits",auto,v=>auto=v),
            T("Closing VOLT also restores changes made during this session.",13,Muted))));
        body.Children.Add(Row(Btn("Review & apply",()=>{
            List<string> ids=new();if(mode)ids.Add(Keys.Keys.First());if(capture)ids.Add(Keys.Keys.Last());if(power&&supported)ids.Add(Power);
            var list=Preview(ids);
            if(list.Count==0){Alert("No changes needed for the selected options.");return;}
            if(MessageBox.Show(Describe(list)+"\n\nApply these changes until restore?","VOLT   /   Confirm session",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            Apply(list);owned=true;seen=Playing();Render(0);
        },true),Btn("Windows Game Mode",()=>Open("ms-settings:gaming-gamemode"))));
    }
    static string Describe(List<Change> list)=>string.Join("\n\n",list.Select(x=>$"{x.Id}\n{x.Before}   →   {x.After}"));
    void Recovery(){
        if(!Active){body.Children.Add(Card(Stack(T("No pending changes",21,Cyan,true),T("A restore file is created before Windows settings change."),Btn("Configure session",()=>Render(1)))));return;}
        try{
            body.Children.Add(Card(Stack(T("Saved Windows settings",20,White,true),T(Describe(Saved()),15,Muted),
                T("Only values still matching VOLT’s changes will be restored.",13,Cyan),
                Btn("Restore originals",()=>{Restore();owned=false;Render(5);},true))));
        }catch(Exception e){body.Children.Add(T(e.Message));}
        body.Children.Add(Btn("Open backup folder",()=>Open(Dir)));
    }
    void EditConfig(){
        if(Config.Active){Config.Undo();Render();Alert("Graphics backup restored.");return;}
        var picker=new Microsoft.Win32.OpenFileDialog{Filter="COD settings|options.*.cst;s.*.txt;s.*.txt0;s.*.txt1"};
        foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"OneDrive","Documents")}){
            var folder=Path.Combine(root,"Call of Duty","players");
            if(Directory.Exists(folder)){picker.InitialDirectory=folder;break;}
        }
        var local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Activision","Call of Duty","Players");
        if(Directory.Exists(local))picker.InitialDirectory=local;
        if(picker.ShowDialog()!=true)return;
        string path=picker.FileName;
        if(new FileInfo(path).Length>4000000)throw new Exception("File too large for a settings file.");
        var bytes=File.ReadAllBytes(path);
        var patch=Config.Patch(bytes,profile,dlss);
        if(patch.edits.Count==0){Alert("No supported changes found. Settings may already match.");return;}
        if(MessageBox.Show(path+"\n\n"+string.Join("\n",patch.edits)+"\n\nSave until manually restored? Cloud sync may copy these edits.","Graphics preview",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        Config.Save(path,bytes,patch.data);Render();Alert("Saved. Verify in the game menu. Restore from Graphics.");
    }
    void PresetCard(){
        var button=Btn(Config.Active?"View graphics backup":"Apply FPS preset",()=>{
            if(Config.Active){Render(2);return;}
            int count=Preset.Apply();
            Render();
            Alert(count==0?"All recognized settings already match. No file changed.":$"Applied {count} settings. Restore the backup in Graphics.");
        },true);
        var row=new DockPanel();
        DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
        row.Children.Add(Stack(T("COD26   /   FPS preset",16,Cyan,true),
            T("Uncaps FPS and lowers effects. Keeps GPU, display and audio settings.",13,Muted)));
        body.Children.Add(Card(row,14));
    }
    void GraphicsPage(){
        PresetCard();
        Profiles();
        string[][] rows={
            new[]{"Native • 100%","Low","Low","Off","Match your stable FPS"},
            new[]{"Quality upscaling if GPU-limited","Normal","Low","Off","Test in a busy drop zone"},
            new[]{"Native • 100%","Normal","Normal","Off","Prioritize consistent frame times"},
            new[]{"Balanced upscaling if needed","Very low","Low","Off","Reduce texture streaming first"}};
        body.Children.Add(Card(Stack(T("COD configuration",17,White,true),
            T("Close the game first. File edits persist until manually restored. Only settings listed in the preview change.",13,Muted),
            Option("DLSS Performance + Transformer (requires DLSS selected in game)",dlss,v=>dlss=v),
            Btn(Config.Active?"Restore graphics backup":"Choose config & preview",EditConfig,true)),14));
        var box=Stack(T("In-game guide",20,White,true),T(video,14,Purple));
        string[] labels={"Render resolution","Texture quality","Shadows","World & weapon motion blur","Testing priority"};
        for(int i=0;i<labels.Length;i++)box.Children.Add(Row(T(labels[i],15,Muted),T(rows[profile][i],15,White,true)));
        box.Children.Add(Row(T("Latency",15,Muted),T(video.Contains("NVIDIA",StringComparison.OrdinalIgnoreCase)?"Try Reflex On if available":"Test with V-Sync off if tearing is acceptable")));
        box.Children.Add(T(hz>0?$"Highest reported refresh  •  {hz} Hz   /   {1000d/hz:0.00} ms per refresh":"Check refresh rate in Windows Display settings.",14,Cyan));
        body.Children.Add(Card(box));
        body.Children.Add(T("Adjust remaining settings in Call of Duty. Options vary by title. Test one change at a time using the same scene.",14,Muted));
        body.Children.Add(Row(Btn("Display settings",()=>Open("ms-settings:display-advanced")),Btn("Compare runs",()=>Render(4),true)));
    }
    void Network(){
        var field=new TextBox{Text=host,FontSize=16,Padding=new Thickness(9),Margin=new(0,10,0,10)};
        var result=T(network,18,Cyan,true);
        var button=Btn(testing?"Testing…":"Run ping test",()=>{},true);
        button.IsEnabled=!testing;
        button.Click+=async(_,_)=>{
            host=field.Text.Trim();
            if(Uri.CheckHostName(host)==UriHostNameType.Unknown){Alert("Enter a hostname or IP address.");return;}
            testing=true;button.IsEnabled=false;
            try{
                using Ping ping=new();List<long> times=new();
                var ip=(await System.Net.Dns.GetHostAddressesAsync(host)).First();
                for(int i=0;i<12;i++){
                    network=result.Text=$"Testing  {i+1} / 12";
                    var reply=await ping.SendPingAsync(ip,1200);
                    if(reply.Status==IPStatus.Success)times.Add(reply.RoundtripTime);
                    await Task.Delay(250);
                }
                var jitter=times.Zip(times.Skip(1),(a,b)=>Math.Abs(a-b)).DefaultIfEmpty().Average();
                network=times.Count==0?"No replies. ICMP may be blocked.":$"{times.Average():0.0} ms average    /    "+(times.Count>1?$"{jitter:0.0} ms jitter":"Jitter unavailable")+$"    /    {(12-times.Count)/12d:P0} loss";
            }catch(Exception e){network=e.Message;}
            finally{testing=false;if(page==3)Render();}
        };
        body.Children.Add(Card(Stack(T("Connection test",21,White,true),T("Destination hostname or IP",14,Muted),field,button,result)));
        body.Children.Add(T("This sends ICMP requests to the selected host. The default is Cloudflare, not a game server. Jitter is the mean absolute difference between consecutive replies.",14,Muted));
    }
    void Bench(){
        body.Children.Add(Btn("Open lightweight sensor check   →",()=>Render(6),true));
        body.Children.Add(Card(Stack(T("Frame-time comparison",21,White,true),
            T("Import a PresentMon-style CSV with MsBetweenPresents or FrameTime in milliseconds. Use one game process and the same route for each run.",14,Muted),
            T("Run label   /   "+profiles[profile],14,Purple),
            Btn("Import frame times",()=>{
                var dlg=new Microsoft.Win32.OpenFileDialog{Filter="CSV files|*.csv"};
                if(dlg.ShowDialog()!=true)return;
                var r=Parse(File.ReadLines(dlg.FileName));
                Directory.CreateDirectory(Dir);
                if(!File.Exists(History))File.WriteAllText(History,"LocalTime,Profile,AverageFPS,OnePercentLow\n");
                File.AppendAllText(History,FormattableString.Invariant($"{DateTime.Now:yyyy-MM-dd HH:mm:ss},{profiles[profile]},{r.avg:F2},{r.low:F2}\n"));
                Render();
            },true))));
        if(!File.Exists(History)){body.Children.Add(T("No runs saved yet.",15,Muted));return;}
        var runs=File.ReadLines(History).Skip(1).Select(s=>s.Split(',')).Where(a=>a.Length==4).Reverse().Take(12).ToList();
        if(runs.Count>1){
            double Diff(int i)=>double.Parse(runs[0][i],CultureInfo.InvariantCulture)-double.Parse(runs[1][i],CultureInfo.InvariantCulture);
            body.Children.Add(T($"Latest vs previous    /    {Diff(2):+0.0;-0.0;0} avg FPS    /    {Diff(3):+0.0;-0.0;0} low FPS",16,Cyan,true));
        }
        body.Children.Add(Row(T("Recorded",13,Muted),T("Profile",13,Muted),T("Average FPS",13,Muted),T("1% low",13,Muted)));
        foreach(var a in runs)body.Children.Add(Row(T(a[0],12),T(a[1]),T(a[2],15,Cyan),T(a[3],15,Purple)));
        body.Children.Add(Btn("Open results folder",()=>Open(Dir)));
    }
    static (double avg,double low) Parse(IEnumerable<string> lines){
        using var it=lines.GetEnumerator();
        if(!it.MoveNext())throw new Exception("Empty file.");
        var cols=it.Current.Split(',').Select(s=>s.Trim(' ','"').ToLowerInvariant()).ToArray();
        int index=Array.FindIndex(cols,s=>s=="msbetweenpresents"||s=="frametime");
        if(index<0)throw new Exception("Missing MsBetweenPresents or FrameTime column.");
        List<double> data=new();
        while(it.MoveNext()){
            var a=it.Current.Split(',');
            if(a.Length==cols.Length&&double.TryParse(a[index].Trim('"'),NumberStyles.Float,CultureInfo.InvariantCulture,out double n))data.Add(n);
        }
        return Frames(data);
    }
    [STAThread] static int Main(string[] args){
        using var mutex=new Mutex(true,"OnlyCredit.Volt.Session",out bool first);
        if(!first)return 1;
        if(args.Contains("--test")){
            Sensors.Test();TestRestore();Config.Test();Preset.Test();
            var data=Parse(new[]{"FrameTime"}.Concat(Enumerable.Repeat("10",99)).Append("20"));
            if(data.low!=50||Math.Abs(data.avg-99.0099)>.01)return 2;
            var engine=new Engine();engine.Sample();if(engine.Total<=0)return 3;
            var app=new Application();var win=new Volt();
            win.Show();win.UpdateLayout();
            foreach(int i in new[]{1,2,3,4,5,6,0}){win.Render(i);win.UpdateLayout();}
            win.demo=true;win.video="Example graphics adapter";win.hz=165;
            win.samples.Clear();
            var rand=new Random(15);
            for(int i=0;i<60;i++)win.samples.Add((42+12*Math.Sin(i*.4)+rand.Next(16),74+8*Math.Cos(i*.55)+rand.Next(12),51+i*.09+rand.Next(3)));
            win.Render(0);win.live.Text="DEMO   /   SAMPLE DATA";win.UpdateLayout();
            foreach(var draw in win.refresh)draw();
            win.UpdateLayout();
            var bmp=new RenderTargetBitmap((int)win.ActualWidth,(int)win.ActualHeight,96,96,PixelFormats.Pbgra32);
            bmp.Render(win);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using var stream=File.Create("preview.png");png.Save(stream);win.Close();return 0;
        }
        return new Application().Run(new Volt());
    }
}

