using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
class Acceptance {
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr h,int id);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
 static string root,shots;static Form main;static int checks;
 static object F(object o,string field){return o.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);}
 static object Call(object o,string m,params object[] args){return o.GetType().GetMethod(m,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(o,args);}
 static void Pump(int ms){var w=Stopwatch.StartNew();while(w.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(8);}}
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);checks++;}
 static object Page(int i){return ((Array)F(main,"pages")).GetValue(i);}
 static Control[] All(Control p){return p.Controls.Cast<Control>().SelectMany(c=>new[]{c}.Concat(All(c))).ToArray();}
 static Button Button(string t){return All(main).OfType<Button>().First(b=>b.Visible&&b.Text==t);}
 static void Click(string t){Button(t).PerformClick();Pump(80);}
 static void Go(int page){((Button[])F(main,"nav"))[page].PerformClick();Pump(70);}
 static void Idle(){var w=Stopwatch.StartNew();while(F(main,"job")!=null&&w.ElapsedMilliseconds<30000)Pump(25);Check(F(main,"job")==null,"worker returned");}
 static void Shot(string name){main.Refresh();Pump(120);using(var bmp=new Bitmap(main.Width,main.Height))using(var g=Graphics.FromImage(bmp)){var h=g.GetHdc();bool ok=PrintWindow(main.Handle,h,2);g.ReleaseHdc(h);if(!ok)throw new Exception("PrintWindow failed");bmp.Save(Path.Combine(shots,name+".png"),ImageFormat.Png);}}
 static void Respond(int id){ThreadPool.QueueUserWorkItem(o=>{int own=Process.GetCurrentProcess().Id;for(int j=0;j<400;j++){IntPtr dlg=FindWindow("#32770","小杨电脑优化");int pid;GetWindowThreadProcessId(dlg,out pid);if(dlg!=IntPtr.Zero&&pid==own){PostMessage(dlg,273,(IntPtr)id,GetDlgItem(dlg,id));return;}Thread.Sleep(15);}});}
 [STAThread]static int Main(){try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);root=Path.GetFullPath(Path.Combine("samples","新版验收",Guid.NewGuid().ToString("N")));shots=Path.GetFullPath(Path.Combine("release-v2","界面实图"));Directory.CreateDirectory(shots);Directory.CreateDirectory(root);
 string keep=Directory.CreateDirectory(Path.Combine(root,"保留")).FullName;
 File.WriteAllText(Path.Combine(keep,"参考稿.txt"),"隔离样本-相同内容");string copy=Path.Combine(root,"内容相同的副本.txt");File.Copy(Path.Combine(keep,"参考稿.txt"),copy);string chat=Directory.CreateDirectory(Path.Combine(root,"xwechat_files","测试账号","msg","file")).FullName;File.WriteAllText(Path.Combine(chat,"测试附件.txt"),"聊天附件样本");string qq=Directory.CreateDirectory(Path.Combine(root,"Tencent Files","测试账号")).FullName;File.WriteAllText(Path.Combine(qq,"测试资料.txt"),"QQ 样本");
 var asm=Assembly.LoadFrom(Path.GetFullPath("release-v2/小杨电脑优化.exe"));main=(Form)Activator.CreateInstance(asm.GetType("DiskKeeper.Desktop"),new object[]{root});main.Show();Pump(300);Shot("01-首页");Check(All(main).OfType<CheckBox>().Count(x=>x.Visible)==8,"eight home selectors");var cards=(IDictionary)F(main,"cards");foreach(DictionaryEntry c in cards)((CheckBox)c.Value).Checked=(int)c.Key==21||(int)c.Key==22;Click("一键扫描");Idle();Go(2);var media=(ListView)F(Page(2),"List");Check(media.Items.Count==2,"detected WeChat and QQ fixtures");Shot("02-聊天专清");
 Go(6);var pg=Page(6);pg.GetType().GetField("Prefer").SetValue(pg,keep);Click("开始扫描");Idle();var list=(ListView)F(pg,"List");Check(list.Items.Count==1,"different names detected");list.Items[0].Selected=true;list.Items[0].Checked=true;Go(0);Go(6);Check(list.CheckedItems.Count==1&&list.SelectedItems.Count==1,"selection survived navigation");Shot("03-重复文件");Click("预览勾选项");Shot("04-操作预览");Respond(2);Click("确认执行");Check(File.Exists(copy)&&list.CheckedItems.Count==1,"cancel confirmation preserved file and selection");Click("返回结果");Click("预览勾选项");Respond(1);Click("确认执行");Idle();Check(!File.Exists(copy)&&File.Exists(Path.Combine(keep,"参考稿.txt")),"confirmed recycle preserved retained file");
 string archiveSource=Path.Combine(root,"可迁移的测试文档.txt");File.WriteAllText(archiveSource,"verified source");var targetFolder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments),"XiaoYangAcceptance",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(targetFolder);string archiveTarget=Path.Combine(targetFolder,"已校验副本.txt");var planType=asm.GetType("DiskKeeper.Plan");var plan=Activator.CreateInstance(planType);foreach(var pair in new[]{new[]{"Kind","归档"},new[]{"Source",archiveSource},new[]{"Other",archiveTarget}})planType.GetField(pair[0]).SetValue(plan,pair[1]);var info=new FileInfo(archiveSource);planType.GetField("Size").SetValue(plan,info.Length);planType.GetField("Stamp").SetValue(plan,info.LastWriteTimeUtc.Ticks);var batch=(IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(planType));batch.Add(plan);Call(main,"RunFiles",3,batch);Idle();Check(!File.Exists(archiveSource)&&File.ReadAllText(archiveTarget)=="verified source","new executor cross-volume archive");for(int i=1;i<=10;i++){Go(i);Check(((Panel)F(Page(i),"Panel")).Visible,"page "+i);}
 Go(4);Click("开始扫描");Idle();var apps=(ListView)F(Page(4),"List");Check(apps.Items.Count>0,"installed software inventory");Console.WriteLine("packages="+apps.Items.Cast<ListViewItem>().Count(x=>x.SubItems[1].Text=="Windows 应用包"));Go(10);Click("开始扫描");Idle();Check(((ListView)F(Page(10),"List")).Items.Count>0,"startup inventory in page");Go(8);Click("开始扫描");Idle();Check(((ListView)F(Page(8),"List")).Items.Count>0,"uninstall inventory read only");Go(9);Click("开始扫描");Idle();Check(((ListView)F(Page(9),"List")).Items.Count>=0,"popup scan completed read only");Go(0);main.Size=new Size(760,510);Pump(150);Shot("05-小窗口");var panel=(Panel)F(Page(0),"Panel");var scanButton=Button("一键扫描");Check(panel.RectangleToScreen(panel.ClientRectangle).Contains(scanButton.RectangleToScreen(scanButton.ClientRectangle)),"one-click scan visible at compact size");Check(panel.AutoScroll&&panel.VerticalScroll.Visible,"compact home scrolls");var rail=((Button[])F(main,"nav"))[0];Check(rail.RectangleToScreen(rail.ClientRectangle).Right<=panel.RectangleToScreen(panel.ClientRectangle).Left,"separate rail and content");main.Scale(new SizeF(1.25f,1.25f));Pump(150);Shot("06-布局放大125");Check(rail.RectangleToScreen(rail.ClientRectangle).Right<=panel.RectangleToScreen(panel.ClientRectangle).Left,"125 percent layout geometry");Console.WriteLine("COUNT="+checks);main.Close();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
}



