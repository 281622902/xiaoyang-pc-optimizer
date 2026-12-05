using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
 protected override CreateParams CreateParams{get{var cp=base.CreateParams;cp.Style&=~0x00C00000;return cp;}}
 void WindowControls(Control brand){
  AccessibleName=Text;
  foreach(Control c in brand.Controls.Cast<Control>().Concat(new[]{brand})){
   c.MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left)return;if(e.Clicks==2){WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;return;}ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);};
  }
  var bar=new FlowLayoutPanel{Size=new Size(98,22),WrapContents=false,Margin=Padding.Empty,Anchor=AnchorStyles.Top|AnchorStyles.Right,Location=new Point(ClientSize.Width-100,0),BackColor=Color.White};
  var labels=new[]{"最小化","最大化或还原","关闭"};var symbols=new[]{"─","□","×"};for(int i=0;i<3;i++){int id=i;var b=new Button{Text=symbols[i],AccessibleName=labels[i],FlatStyle=FlatStyle.Flat,Size=new Size(32,22),Margin=Padding.Empty,BackColor=Color.White};b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{if(id==0)WindowState=FormWindowState.Minimized;else if(id==1)WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;else Close();};bar.Controls.Add(b);tips.SetToolTip(b,labels[i]);}
  Controls.Add(bar);bar.BringToFront();
 }
}
}
