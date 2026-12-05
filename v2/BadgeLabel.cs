using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace DiskKeeper {
sealed class BadgeLabel:Label {
 public BadgeLabel(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);BorderStyle=BorderStyle.None;TabStop=false;}
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Parent==null?SystemColors.Control:Parent.BackColor);}
 protected override void OnPaint(PaintEventArgs e){
  int h=ClientSize.Height,w=ClientSize.Width;if(h<2||w<2)return;float d=Math.Min(h-1,Math.Min(w-1,Math.Max(5,h*0.6f)));
  using(var path=new GraphicsPath())using(var fill=new SolidBrush(BackColor)){
   path.AddArc(0,0,d,d,180,90);path.AddArc(w-1-d,0,d,d,270,90);path.AddArc(w-1-d,h-1-d,d,d,0,90);path.AddArc(0,h-1-d,d,d,90,90);path.CloseFigure();
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.FillPath(fill,path);}
  TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
 }
 public void Place(){if(Parent==null)return;var size=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);int scale=Math.Max(1,(int)Math.Round(Font.Height/12d));Size=new Size(size.Width+6*scale,size.Height+2*scale);Location=new Point(Parent.ClientSize.Width-Width-4*scale,scale);BringToFront();}
}
}
