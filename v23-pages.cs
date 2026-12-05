using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class PageProbe {
 static Form form;
 static string shots,root;static string distribution=Environment.GetEnvironmentVariable("XY_TEST_RELEASE")??"release-v2.3";
 static int checks;
 static object F(object o,string n){return o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);}
 static void Set(object o,string n,object value){o.GetType().GetField(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,value);}
 static object Call(object o,string n,params object[] args){return o.GetType().GetMethod(n,BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).Invoke(o,args);}
 static object Page(int p){return ((Array)F(form,"pages")).GetValue(p);}
 static void Pump(int ms){var w=Stopwatch.StartNew();do{Application.DoEvents();Thread.Sleep(5);}while(w.ElapsedMilliseconds<ms);}
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);checks++;}
 static Control[] All(Control c){return c.Controls.Cast<Control>().SelectMany(child=>new[]{child}.Concat(All(child))).ToArray();}
 static Button Btn(string txt){return All(form).OfType<Button>().First(x=>x.Visible&&x.Text==txt);}
 static void Go(int n){((Button[])F(form,"nav"))[n].PerformClick();Pump(35);Check((int)F(form,"active")==n,"selected navigation "+n);}
 static void Hover(Control c){Cursor.Position=c.PointToScreen(new Point(3,3));Pump(80);}
 static void Click(Control c){c.GetType().GetMethod("OnClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(c,new object[]{EventArgs.Empty});Pump(50);}
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr w,IntPtr dc,uint f);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 static Bitmap Frame(){form.Refresh();Pump(70);var b=new Bitmap(form.Width,form.Height);using(var g=Graphics.FromImage(b)){if(distribution!="release-v2.3"&&form.TopMost){form.Activate();Pump(75);if(GetForegroundWindow()==form.Handle&&Screen.FromControl(form).Bounds.Contains(form.Bounds)){g.CopyFromScreen(form.Location,Point.Empty,form.Size);return b;}}var dc=g.GetHdc();bool ok=PrintWindow(form.Handle,dc,2);g.ReleaseHdc(dc);if(!ok)throw new IOException("capture");}return b;}
 static void Save(string n){using(var b=Frame())b.Save(Path.Combine(shots,n+".png"),ImageFormat.Png);}
 static void Idle(){var w=Stopwatch.StartNew();while(F(form,"job")!=null&&w.Elapsed.TotalSeconds<45)Pump(20);Check(F(form,"job")==null,"worker stopped");}
 static void Home(){var cards=(IDictionary)F(form,"cards");var c=(CheckBox)cards[1];var card=c.Parent;var note=card.Controls.OfType<Label>().First();
  Hover((Control)F(form,"status"));using(var before=Frame()){
   Hover(note);Save("01-首页移入");using(var after=Frame()){var delta=card.PointToScreen(Point.Empty);var origin=form.Bounds.Location;Check(before.GetPixel(delta.X-origin.X+1,delta.Y-origin.Y+1)!=after.GetPixel(delta.X-origin.X+1,delta.Y-origin.Y+1),"actual hover changes border");}}
  Click(note);Check(!c.Checked,"card click toggled once");Hover((Control)F(form,"status"));Check(!c.Checked,"leave preserves unchecked");Save("01-首页移出");c.AccessibilityObject.DoDefaultAction();Check(c.Checked,"direct checkbox toggled once");
  foreach(DictionaryEntry p in cards)((CheckBox)p.Value).Checked=(int)p.Key==1;
  Set(Page(1),"Scope",@"C:\\");Btn("一键扫描").PerformClick();Pump(80);Check(((Panel)F(form,"scanPanel")).Visible,"activity displayed");Save("01-首页扫描");Idle();Check((int)F(form,"active")==0&&Btn("立即处理").Visible,"returned to home with results");Save("01-首页完成");
 }
 [STAThread]static int Main(string[] args){try{if(args.Length==1&&(args[0]=="dupe-load"||args[0]=="components"))UsePrivateDesktop();if(args.Length==1&&args[0]=="--popup-catalog"){CatalogWindows();return 0;}if(args.Length==2&&args[0]=="--view"){Application.Run(new Form{Text=args[1],Width=280,Height=100});return 0;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);root=Environment.GetEnvironmentVariable("XY_AUDIT_ROOT")??Path.GetFullPath(Path.Combine("samples",distribution=="release-v2.3"?"V23逐页":"V231逐页"));Directory.CreateDirectory(root);shots=Directory.CreateDirectory(Path.GetFullPath(Path.Combine(distribution,"逐页实测"))).FullName;
  var exe=Assembly.LoadFrom(Path.GetFullPath(Path.Combine(distribution,"小杨电脑优化.exe")));form=(Form)Activator.CreateInstance(exe.GetType("DiskKeeper.Desktop"),new object[]{args[0].EndsWith("-live")?null:root});if(distribution!="release-v2.3")form.Size=new Size(1000,640);form.TopMost=true;form.Show();form.Activate();Pump(250);
  if(args[0]=="components")Components();else if(args[0]=="dupe-load")DuplicateLoad();else if(args[0].StartsWith("new-"))NewPage(args[0]);else if(args[0]=="home")Home();else More(args[0]);
  Console.WriteLine("COUNT="+checks);form.Close();return 0;}catch(Exception ex){Console.WriteLine(ex);return 1;}}
 static partial void NewPage(string stage);
 static partial void More(string stage);
}
