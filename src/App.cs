using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Threading.Tasks;
using Microsoft.Win32;

partial class Manager {
 Window w;string path;bool en,busy;int tab=-1;
 Engine.Snapshot cur;int[] rates=Engine.Stock();
 T Get<T>(string id) where T:class{return (T)w.FindName(id);}
 Button B(string id){return Get<Button>(id);}
 TextBlock Txt(string id){return Get<TextBlock>(id);}
 string L(string a,string b){return en?b:a;}
 static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 int Pending(){return cur==null?0:Boss.List.Count(b=>cur.Rates[b.Key]!=rates[b.Key]);}
 void Labels(){
  B("Lang").Content=L("English","中文");B("Browse").Content=L("选择游戏","Browse");
  B("Scan").Content=L("重新校验","Verify");
  Txt("Heading").Text=L("Boss 生命上限","Boss health limits");
  B("Half").Content=L("推荐半血","Half HP");B("Stock").Content=L("全部原值","Stock values");B("Double").Content=L("双倍挑战","Double HP");
  B("Doku").Content=L("仅改 Doku 至 25%","Set Doku to 25%");
  B("Doku").ToolTip=L("仅调整 Doku，其他滑块保留当前设置。","Keeps the other sliders unchanged.");
  foreach(string s in new[]{"Half","Double"})B(s).ToolTip=L("调整前 3 类的 24 组参数，同时将可选项重置为原版。","Sets the first 24 groups and resets optional groups to stock.");
  Txt("Hint").Text=L("搜索 Boss 或组号","Find boss or ID");
  B("Apply").Content=L("应用设置","Apply changes");B("Undo").Content=L("还原血量","Undo HP");
  Txt("Foot").Text=L("退出游戏后再应用。预留一份封包的空间。冲突组自动跳过，首次应用保留备份。","Close the game. Keep space for a full archive. Conflicting groups are skipped.");
  Txt("Folder").Text=path??L("请选择游戏主程序","Select the game executable");Txt("Folder").ToolTip=path;
  Tabs();Render();
 }
 void Tabs(){
  var bar=Get<StackPanel>("Tabs");bar.Children.Clear();
  string[] labels=en?new[]{"All","Fiends","Story","Multi-part","Optional","Pending","Conflicts"}:new[]{"全部","魔神与幻心","主线与变体","多部位","可选项","待应用","冲突"};
  for(int j=0;j<labels.Length;j++){
   int cat=j-1;
   var b=new Button{Content=labels[j],Margin=new Thickness(0,0,4,0),Padding=new Thickness(8,7,8,7),FontSize=13,
    Background=ColorOf(tab==cat?"#E6E7EB":"#202329"),Foreground=ColorOf(tab==cat?"#181B20":"#C4C8D0")};
   b.Click+=(s,e)=>{tab=cat;Get<TextBox>("Search").Clear();Tabs();Render();};bar.Children.Add(b);
  }
 }
 static TextBlock Text(string value,int size,string color){
  return new TextBlock{Text=value,FontSize=size,Foreground=ColorOf(color),VerticalAlignment=VerticalAlignment.Center};
 }
 static void Add(Grid grid,FrameworkElement item,int c){Grid.SetColumn(item,c);grid.Children.Add(item);}
 void Render(){
  var list=Get<StackPanel>("Rows");list.Children.Clear();Get<ScrollViewer>("Scroll").ScrollToTop();
  var q=Get<TextBox>("Search").Text.Trim().ToLowerInvariant();
  Txt("Hint").Visibility=q.Length==0?Visibility.Visible:Visibility.Hidden;
  Txt("Tip").Text=tab==5&&q.Length==0?L("这些组的血量与记录不符。预设、单独调整和还原都会跳过它们。","HP differs from the recorded values. All changes and undo skip these groups."):tab==4&&q.Length==0?L("对照当前安装值 → 待应用值。重新点待应用可刷新列表。","Installed → pending. Select Pending again to refresh this list."):tab==3?L("蜘蛛坦克默认保持原版，特殊变体最高 100%。量产型和高阶魔神兵也会影响普通遭遇。","Special tank capped at 100%. Production types and High Vangelf can affect regular encounters."):
    L("左侧显示原版 → 目标值。滑块每档 5%，右侧可单独还原。推荐与双倍预设均保留可选项原值。","Stock → target. Each step is 5%. Half and Double reset optional groups to stock.");
  if(cur==null){Update();return;}
  foreach(var boss in Boss.List){
   var item=boss;int k=item.Key;
   if(q.Length==0 && tab==5 && !cur.Locked[k])continue;
   if(q.Length==0 && tab==4 && cur.Rates[k]==rates[k])continue;
   if(q.Length==0 && tab>=0 && tab<4 && item.Category!=tab)continue;
   if(q.Length>0 && !(item.Zh+" "+item.En+" "+k).ToLowerInvariant().Contains(q))continue;
   var grid=new Grid{Height=60,Margin=new Thickness(5,0,4,0)};
   foreach(int width in new[]{242,0,72,65})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=width==0?new GridLength(1,GridUnitType.Star):new GridLength(width)});
   var first=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   var title=Text(L(item.Zh,item.En),14,"#F6F6F8");title.FontWeight=FontWeights.SemiBold;
   title.ToolTip="#"+k+"  "+item.En;first.Children.Add(title);var sub=Text("",12,"#ADB4BF");
   sub.TextTrimming=TextTrimming.CharacterEllipsis;first.Children.Add(sub);Add(grid,first,0);
   if(cur.Locked[k]){
    sub.Text=L("保留外部血量  ·  #","External HP kept  ·  #")+k;sub.Foreground=ColorOf("#EAC17C");
    var note=Text(L("血量冲突，已跳过","HP conflict · skipped"),13,"#EAC17C");
    Grid.SetColumnSpan(note,3);note.HorizontalAlignment=HorizontalAlignment.Right;Add(grid,note,1);
    list.Children.Add(new Border{Child=grid,BorderThickness=new Thickness(0,0,0,1),BorderBrush=ColorOf("#2B3036")});continue;
   }
   var sl=new Slider{Minimum=25,Maximum=item.Max,TickFrequency=5,SmallChange=5,LargeChange=5,IsSnapToTickEnabled=true,Value=rates[k],VerticalAlignment=VerticalAlignment.Center,IsMoveToPointEnabled=true};
   sl.ToolTip=L("原版倍率","Rate")+"   25% – "+item.Max+"%";Add(grid,sl,1);
   var pct=Text("",15,"#FFFFFF");pct.FontWeight=FontWeights.Bold;pct.TextAlignment=TextAlignment.Center;Add(grid,pct,2);
   var reset=new Button{Content="100%",Padding=new Thickness(6,5,6,5),VerticalAlignment=VerticalAlignment.Center,FontSize=12};
   reset.Click+=(s,e)=>sl.Value=100;Add(grid,reset,3);
   var values=Engine.Values(cur.Source,k);
   Action refresh=()=>{
    int rate=(int)Math.Round(sl.Value/5)*5;rates[k]=rate;
    pct.Text=rate+"%";pct.Foreground=ColorOf(rate==100?"#BFC4CC":rate>100?"#EAC17C":"#FF8D7E");
    sub.Text=Boss.Format(values,tab==4 && q.Length==0?cur.Rates[k]:100)+"  →  "+Boss.Format(values,rate);sub.ToolTip=sub.Text+"  ·  "+L("已安装 ","Installed ")+cur.Rates[k]+"%";
    reset.IsEnabled=rate!=100;
   };
   sl.ValueChanged+=(s,e)=>{refresh();Update();};refresh();
   list.Children.Add(new Border{Child=grid,BorderThickness=new Thickness(0,0,0,1),BorderBrush=ColorOf("#2B3036")});
  }
  if(list.Children.Count==0)list.Children.Add(Text(tab==5&&q.Length==0?L("未发现血量冲突","No HP conflicts"):L("没有匹配项","No matches"),14,"#CCCCCC"));
  Update();
 }
 void Update(){
  bool enabled=cur!=null&&!busy;
  int n=Pending();
  Txt("Summary").Text=cur==null?"Steam 6998163":L("已修改 "+Boss.List.Count(x=>cur.Rates[x.Key]!=100)+" 组    /    待应用 "+n+" 组",Boss.List.Count(x=>cur.Rates[x.Key]!=100)+" modified   /   "+n+" pending");
  if(cur!=null && cur.Conflicts>0)Txt("Summary").Text+=L("    /    跳过 "+cur.Conflicts+" 组","   /   "+cur.Conflicts+" skipped");
  B("Undo").IsEnabled=enabled&&cur.HasBackup;
  B("Apply").IsEnabled=enabled&&n>0;
  foreach(var key in new[]{"Presets","Doku","Rows"})Get<FrameworkElement>(key).IsEnabled=enabled;
  B("Doku").IsEnabled=enabled && !cur.Locked[76];
  Get<StackPanel>("Top").IsEnabled=!busy;
  Get<System.Windows.Controls.ProgressBar>("Busy").IsIndeterminate=busy;
  if(!busy&&cur!=null){
    string line=n>0?L("有未应用的更改。","Pending changes."):cur.HasBackup?L("血量补丁已启用。","HP patch active."):L("角色表校验通过。","Character table verified.");
    if(cur.Conflicts>0)line+=L(" 查看「冲突」了解跳过的组。"," See Conflicts for skipped groups.");
    if(cur.OldIgnored)line+=L(" 旧备份未采用。"," Legacy backup ignored.");
    Txt("Status").Text=line;
  }
 }
 async void Run(int action){
  if(busy)return;
  if(path==null){Txt("Status").Text=L("未找到游戏，请手动选择。","Game not found. Select the game EXE.");return;}
  var settings=action==2?Engine.Stock():(int[])rates.Clone();
  bool restore=settings.SequenceEqual(Engine.Stock());
  if(action!=0){
   string msg=restore?L("仅还原本工具管理的血量？其他修改将保留。","Undo managed HP changes and keep unrelated edits?"):
    L("应用以下倍率变更？","Apply these changes?")+"\n"+String.Join("\n",Boss.List.Where(b=>settings[b.Key]!=cur.Rates[b.Key]).Select(b=>L(b.Zh,b.En)+"   "+cur.Rates[b.Key]+"% → "+settings[b.Key]+"%").Take(8))+
    (Pending()>8?L("\n共 "+Pending()+" 组，其中部分未列出。","\n"+Pending()+" groups in total. First 8 shown."):"");
   if(cur.Conflicts>0)msg+=L("\n\n跳过冲突组：","\n\nSkipped conflicts: ")+String.Join(", ",Boss.List.Where(x=>cur.Locked[x.Key]).Select(x=>L(x.Zh,x.En)));
   if(MessageBox.Show(w,msg+"\n\n"+path,"NG3RE",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  }
  busy=true;Update();Txt("Status").Text=action==0?L("正在读取封包目录和血量记录…","Reading archive and HP records…"):L("正在核对、写入并回读，请勿启动游戏…","Checking, writing and verifying. Keep the game closed…");
  try{
   cur=await Task.Run(()=>action==0?Engine.State(path):Engine.Save(path,cur,settings));
   rates=(int[])cur.Rates.Clone();busy=false;Render();
  }catch(Exception e){cur=null;busy=false;Render();Txt("Status").Text=L("操作已停止。","Stopped. ")+e.Message;}
 }
 bool Discard(){return Pending()==0||MessageBox.Show(w,L("放弃未应用的更改？","Discard pending changes?"),"NG3RE",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
 void Start(bool smoke){
  using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream("UI.xaml"))w=(Window)XamlReader.Load(f);
  path=Detect();Labels();
  B("Lang").Click+=(s,e)=>{en=!en;Labels();};
  B("Browse").Click+=(s,e)=>{
    var dlg=new OpenFileDialog{Filter="Razor's Edge|"+Engine.Game+".exe",CheckFileExists=true};
    if(dlg.ShowDialog(w)!=true||!Path.GetFileName(dlg.FileName).Equals(Engine.Game+".exe",StringComparison.OrdinalIgnoreCase)||!Discard())return;
    path=Path.Combine(Path.GetDirectoryName(dlg.FileName),"databin","databin");cur=null;Labels();Run(0);
  };
  B("Scan").Click+=(s,e)=>{if(Discard())Run(0);};
  B("Apply").Click+=(s,e)=>Run(1);B("Undo").Click+=(s,e)=>Run(2);
  B("Half").Click+=(s,e)=>{rates=cur.Allowed(Engine.Preset(50));Render();};
  B("Double").Click+=(s,e)=>{rates=cur.Allowed(Engine.Preset(200));Render();};
  B("Stock").Click+=(s,e)=>{rates=Engine.Stock();Render();};
  B("Doku").Click+=(s,e)=>{rates[76]=25;tab=-1;Get<TextBox>("Search").Text="Doku";Tabs();Render();};
  Get<TextBox>("Search").TextChanged+=(s,e)=>Render();
  w.Closing+=(s,e)=>{e.Cancel=busy||!Discard();};
  if(smoke){
   path=Environment.GetEnvironmentVariable("NG3RE_SMOKE_FILE")??path;
   cur=Engine.State(path);rates=cur.Allowed(Engine.Preset(50));Render();
   Action<string> click=(id)=>B(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(cur.Conflicts>0){
     click("Double");click("Half");
     ((Button)Get<StackPanel>("Tabs").Children[6]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     Engine.Check(Get<StackPanel>("Rows").Children.Count==cur.Conflicts && Boss.List.All(x=>!cur.Locked[x.Key] || rates[x.Key]==100) && B("Doku").IsEnabled==!cur.Locked[76],"blocked UI");
   }else{
   click("Double");Engine.Check(rates[76]==200 && rates[8]==100,"double preset");
   click("Doku");Engine.Check(rates[76]==25 && rates[53]==200 && Get<StackPanel>("Rows").Children.Count==1,"Doku");
   var first=(Grid)((Border)Get<StackPanel>("Rows").Children[0]).Child;
   ((Slider)first.Children[1]).Value=135;Engine.Check(rates[76]==135,"slider");
   ((Button)first.Children[3]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Engine.Check(rates[76]==100,"individual reset");
   click("Lang");click("Half");Get<TextBox>("Search").Clear();
   ((Button)Get<StackPanel>("Tabs").Children[5]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   Engine.Check(Get<StackPanel>("Rows").Children.Count==Math.Max(Pending(),1),"pending");
   ((Button)Get<StackPanel>("Tabs").Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));click("Lang");
   }
   Console.WriteLine("UI checks OK");
   var root=(FrameworkElement)w.Content;w.Content=null;
   root.Measure(new Size(900,744));root.Arrange(new Rect(0,0,900,744));root.UpdateLayout();
   var pic=new RenderTargetBitmap(900,744,96,96,PixelFormats.Pbgra32);pic.Render(root);
   var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(pic));using(var o=File.Create("work/rc.png"))enc.Save(o);
   Console.WriteLine("rows="+Get<StackPanel>("Rows").Children.Count+" changes="+Pending());return;
  }
  w.Loaded+=(s,e)=>Run(0);w.ShowDialog();
 }
 [STAThread] public static void Main(){
 #if SMOKE
 new Manager().Start(true);
 #else
 try{new Manager().Start(false);}catch(Exception ex){MessageBox.Show(ex.Message,"NG3RE");}
 #endif
 }
}
