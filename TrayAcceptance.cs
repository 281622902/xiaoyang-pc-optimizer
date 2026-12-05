using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;
class TrayAcceptance {
 static T Field<T>(object o,string n){return (T)o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("PASS "+s);}
 [STAThread]static void Main(){Application.EnableVisualStyles();var a=Assembly.LoadFrom(Path.Combine("release","小杨电脑优化.exe"));var main=(Form)Activator.CreateInstance(a.GetType("DiskKeeper.Desktop"));main.Shown+=(o,e)=>main.BeginInvoke((Action)(()=>{
  var monitor=Field<object>(main,"monitor");var type=monitor.GetType();var widget=Field<Form>(monitor,"widget");var tray=Field<NotifyIcon>(monitor,"tray");var sample=Field<Timer>(monitor,"timer");bool closed=false;main.FormClosed+=(s,t)=>closed=true;
  foreach(var size in new[]{new Size(1020,640),new Size(760,480)}){main.Size=size;main.PerformLayout();var nav=Field<FlowLayoutPanel>(main,"navigation");var home=Field<Panel>(main,"home");Check(nav.RectangleToScreen(nav.ClientRectangle).Right<=home.RectangleToScreen(home.ClientRectangle).Left,"navigation and content disjoint "+size);}
  using(var g=main.CreateGraphics())Console.WriteLine("DPI="+g.DpiX);
  type.GetMethod("Start").Invoke(monitor,null);Check(widget.Visible&&tray.Visible&&sample.Enabled,"widget and notification icon active");main.Close();Check(!main.Visible&&!closed,"close to tray");
  ((ToolStripMenuItem)tray.ContextMenuStrip.Items[0]).PerformClick();Check(main.Visible,"restore main window");((ToolStripMenuItem)tray.ContextMenuStrip.Items[1]).PerformClick();Check(!widget.Visible&&!sample.Enabled,"hide pauses sampling");
  ((ToolStripMenuItem)tray.ContextMenuStrip.Items[1]).PerformClick();Check(widget.Visible&&sample.Enabled,"resume sampling");((ToolStripMenuItem)tray.ContextMenuStrip.Items[3]).PerformClick();Check(closed&&!tray.Visible,"exit stops monitoring");
 }));Application.Run(main);}
}
