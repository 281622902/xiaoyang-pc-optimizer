using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
sealed class PopupRules:IDisposable {
 delegate bool Visitor(IntPtr h,IntPtr arg);
 [DllImport("user32")]static extern bool EnumWindows(Visitor visit,IntPtr arg);
 [DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 internal class Item {public IntPtr H;public string Exe,Title,Class,Position;public int Pid;public int Hits;public string Key{get{return Exe+"\n"+Class+"\n"+Title;}}public override string ToString(){return Path.GetFileName(Exe)+"  ·  "+Title;}}
 readonly Timer timer=new Timer{Interval=3000};readonly Dictionary<string,Item> rules=new Dictionary<string,Item>();readonly Dictionary<IntPtr,Item> hidden=new Dictionary<IntPtr,Item>();readonly Action<string> record;
 internal static readonly string[] Titles={"更新QQ手机版","腾讯新闻","腾讯网迷你版","重庆生活第一网","尊敬的拍拍用户","迷你腾讯视频","小火箭通用加速","QQ网购每日精选---QQ网购，轻松购","QQ旅游","拍拍免费领红包","腾讯网新闻","每日精选","QQ网购电器城","腾讯视频推荐","QQ网购疯抢节","QQ网购充值中心","财付通彩票","财付通优惠","QQ彩贝","QQ网购","QQ网购-旅游","腾讯大粤网新闻","QQ会员活动","拍拍男装","QQ International Today","抢福袋迎疯抢节","易迅数码商城","QQ农场送礼"};
 internal static bool Matches(Item rule,Item window){return String.Equals(rule.Exe,window.Exe,StringComparison.OrdinalIgnoreCase)&&rule.Title==window.Title&&(rule.Class==window.Class||rule.Class==null&&Titles.Contains(window.Title));}
 Item Match(Item window){Item actual;if(rules.TryGetValue(window.Key,out actual))return actual;return rules.TryGetValue(window.Exe+"\n\n"+window.Title,out actual)&&Matches(actual,window)?actual:null;}
 public PopupRules(Action<string> log){record=log;timer.Tick+=(s,e)=>{foreach(var i in Windows()){var rule=Match(i);if(rule!=null&&ShowWindowAsync(i.H,0)){hidden[i.H]=i;rule.Hits++;record("隐藏已指定窗口 "+i);}}};}
 [StructLayout(LayoutKind.Sequential)]struct Bounds{public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds r);
 internal static List<Item> Windows(){var list=new List<Item>();int self=Process.GetCurrentProcess().Id;EnumWindows(delegate(IntPtr h,IntPtr unused){if(!IsWindowVisible(h))return true;int pid;GetWindowThreadProcessId(h,out pid);if(pid==self)return true;var title=new StringBuilder(512);GetWindowText(h,title,512);if(title.Length==0)return true;var cls=new StringBuilder(128);GetClassName(h,cls,128);
  try{using(var p=Process.GetProcessById(pid)){string path=p.MainModule.FileName;if(Core.Under(path,Environment.GetFolderPath(Environment.SpecialFolder.Windows)))return true;Bounds rect;string position=GetWindowRect(h,out rect)?rect.Left+", "+rect.Top:null;list.Add(new Item{Pid=pid,H=h,Position=position,Exe=path,Class=cls.ToString(),Title=title.ToString()});}}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}catch(ArgumentException){}return true;},IntPtr.Zero);return list;}
 public bool ConfigureQQ(Form owner){
  string exe=Installed.Read().Where(a=>a.Name=="腾讯QQ"||a.Name=="QQ").Where(a=>Path.IsPathRooted(a.Location)).SelectMany(a=>new[]{Path.Combine(a.Location,@"Bin\QQ.exe"),Path.Combine(a.Location,"QQ.exe")}).FirstOrDefault(p=>File.Exists(p)&&Recognized(new Item{Exe=p,Title=Titles[0]}));
  return ConfigureTitles(owner,exe);
 }
 bool ConfigureTitles(Form owner,string exe){
  using(var dialog=new Form{Text="QQ 标题规则",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(470,490),MinimumSize=new Size(370,320)}){
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),ColumnCount=1,RowCount=3};
   layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));dialog.Controls.Add(layout);
   var tip=new Label{AutoSize=true,MaximumSize=new Size(420,0),Text=exe==null?"未从安装登记核实 QQ.exe，可查看标题。":"仅在本次运行中隐藏所选标题的 QQ 窗口。重新打开此页可取消规则并恢复窗口。"};layout.Controls.Add(tip);
   var checks=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,Enabled=exe!=null};layout.Controls.Add(checks);
   var choices=Titles.Select(t=>new Item{Exe=exe,Title=t}).ToArray();foreach(var item in choices)checks.Items.Add(item.Title,rules.ContainsKey(item.Key));
   var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};layout.Controls.Add(bar);
   var apply=new RoundedButton{Text="确认应用",AutoSize=true,Enabled=exe!=null,DialogResult=DialogResult.OK};var back=new RoundedButton{Text="返回",AutoSize=true,DialogResult=DialogResult.Cancel};bar.Controls.Add(apply);bar.Controls.Add(back);dialog.CancelButton=back;
   if(dialog.ShowDialog(owner)!=DialogResult.OK)return false;
   bool changed=false;for(int i=0;i<choices.Length;i++){var item=choices[i];if(checks.GetItemChecked(i)==rules.ContainsKey(item.Key))continue;changed=true;if(checks.GetItemChecked(i))Enable(item);else Stop(item);}return changed;
  }
 }
 public Item[] Active(){return rules.Values.ToArray();}
 public bool Contains(Item i){return rules.ContainsKey(i.Key);}
 public void Stop(Item item){rules.Remove(item.Key);record("停用窗口规则 "+item);foreach(var pair in hidden.Where(x=>Matches(item,x.Value)&&Match(x.Value)==null).ToArray()){int pid;GetWindowThreadProcessId(pair.Key,out pid);if(pid==pair.Value.Pid)ShowWindowAsync(pair.Key,8);hidden.Remove(pair.Key);}if(rules.Count==0)timer.Stop();}
 public static bool Recognized(Item item){
  if(!String.Equals(Path.GetFileName(item.Exe),"QQ.exe",StringComparison.OrdinalIgnoreCase))return false;
  if(!Titles.Contains(item.Title))return false;
  try{string company=FileVersionInfo.GetVersionInfo(item.Exe).CompanyName??"";return company.Contains("腾讯")||company.IndexOf("Tencent",StringComparison.OrdinalIgnoreCase)>=0;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 public void Enable(Item item){if(rules.ContainsKey(item.Key))return;rules[item.Key]=item;timer.Start();record("启用窗口规则 "+item);} public string[] Describe(){return rules.Values.Select(x=>x.ToString()).ToArray();} public void Show(Form owner){using(var f=new Form{Text="指定窗口拦截",Size=new Size(700,410),StartPosition=FormStartPosition.CenterParent}){
  var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52};f.Controls.Add(list);f.Controls.Add(bar);
  Action refresh=()=>{list.Items.Clear();list.Items.AddRange(Windows().Cast<object>().ToArray());};var reload=new RoundedButton{Text="重新读取",AutoSize=true};reload.Click+=(s,e)=>refresh();bar.Controls.Add(reload);
  var add=new RoundedButton{Text="拦截选中窗口",AutoSize=true};add.Click+=(s,e)=>{var i=list.SelectedItem as Item;if(i==null)return;if(MessageBox.Show("本次运行期间，隐藏此程序标题与窗口类型完全相同的窗口？\n"+i,"指定窗口拦截",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;rules[i.Key]=i;timer.Start();record("启用指定窗口规则："+i);};bar.Controls.Add(add);
  var stop=new RoundedButton{Text="全部停用并恢复显示",AutoSize=true};stop.Click+=(s,e)=>{Restore();refresh();};bar.Controls.Add(stop);refresh();f.ShowDialog(owner);}}
 public void Restore(){timer.Stop();rules.Clear();foreach(var i in hidden.Values){int pid;GetWindowThreadProcessId(i.H,out pid);if(pid==i.Pid)ShowWindowAsync(i.H,8);}hidden.Clear();}
 public void Dispose(){Restore();timer.Dispose();}
}
}


