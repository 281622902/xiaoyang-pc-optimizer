using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace DiskKeeper {
sealed class CapacityDial:Control {
 public double Ratio;
 public CapacityDial(){DoubleBuffered=true;AccessibleName="系统盘已用比例";}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;int size=Math.Min(Width-16,Height-24);if(size<24)return;
  var r=new Rectangle((Width-size)/2,(Height-size)/2,size,size);using(var track=new Pen(Color.FromArgb(205,230,224),8))using(var ink=new Pen(Color.FromArgb(36,167,136),8)){g.DrawArc(track,r,-90,359.9f);ink.StartCap=LineCap.Round;ink.EndCap=LineCap.Round;g.DrawArc(ink,r,-90,(float)(Ratio*359.9));}
  var top=new Rectangle(0,Height/2-26,Width,39);using(var font=new Font("Segoe UI",19,FontStyle.Bold))TextRenderer.DrawText(g,(Ratio*100).ToString("0")+"%",font,top,Color.FromArgb(17,99,82),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);TextRenderer.DrawText(g,"C 盘已用",Font,new Rectangle(0,Height/2+8,Width,26),ForeColor,TextFormatFlags.HorizontalCenter);
 }
}
}
