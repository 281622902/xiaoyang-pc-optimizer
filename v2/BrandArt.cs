using System.Drawing;
using System.Drawing.Drawing2D;
namespace DiskKeeper {
public static class BrandArt {
 public static Bitmap Draw(int size){
  var bitmap=new Bitmap(size,size);
  using(var g=Graphics.FromImage(bitmap)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(size/64f,size/64f);
   var bounds=new RectangleF(1,1,62,62);
   using(var tile=new GraphicsPath()){
    tile.AddArc(1,1,20,20,180,90);tile.AddArc(43,1,20,20,270,90);
    tile.AddArc(43,43,20,20,0,90);tile.AddArc(1,43,20,20,90,90);tile.CloseFigure();
    using(var paint=new LinearGradientBrush(bounds,Color.FromArgb(112,216,128),Color.FromArgb(0,129,112),65f))g.FillPath(paint,tile);
   }
   using(var rim=new Pen(Color.White,3.6f)){
    rim.LineJoin=LineJoin.Round;rim.StartCap=rim.EndCap=LineCap.Round;
    g.DrawLines(rim,new[]{new Point(10,39),new Point(16,24),new Point(39,24)});
    g.DrawLines(rim,new[]{new Point(10,39),new Point(10,48),new Point(49,48),new Point(49,39),new Point(10,39)});
    g.DrawLine(rim,16,44,19,44);
   }
   using(var handle=new Pen(Color.FromArgb(255,218,112),5)){handle.StartCap=handle.EndCap=LineCap.Round;g.DrawLine(handle,49,12,36,29);}
   using(var head=new SolidBrush(Color.White))g.FillPolygon(head,new[]{new Point(32,25),new Point(41,31),new Point(35,40),new Point(23,34)});
  }
  return bitmap;
 }
}
}
