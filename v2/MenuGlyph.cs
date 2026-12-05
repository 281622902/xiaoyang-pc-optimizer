using System.Drawing;
using System.Drawing.Drawing2D;
namespace DiskKeeper {
partial class Desktop {
 static void PaintRawMenuGlyph(Graphics graphics,int page,float x,float y,float size,bool selected){
  var state=graphics.Save();graphics.TranslateTransform(x,y);graphics.ScaleTransform(size/20f,size/20f);graphics.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pen=new Pen(selected?Color.FromArgb(15,158,133):Color.FromArgb(97,151,154),1.35f)){
   pen.StartCap=LineCap.Round;pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;
   switch(page){
    case 0:graphics.DrawLines(pen,new[]{new Point(1,9),new Point(10,2),new Point(19,9)});graphics.DrawLines(pen,new[]{new Point(4,8),new Point(4,18),new Point(9,18),new Point(9,12),new Point(12,12),new Point(12,18),new Point(16,18),new Point(16,8)});break;
    case 1:graphics.DrawRectangle(pen,3,7,14,10);graphics.DrawLine(pen,2,6,18,6);graphics.DrawArc(pen,7,1,6,8,180,180);graphics.DrawLine(pen,7,10,7,14);graphics.DrawLine(pen,12,10,12,14);break;
    case 2:graphics.DrawArc(pen,2,3,14,12,60,275);graphics.DrawEllipse(pen,9,9,9,7);graphics.DrawLine(pen,4,12,3,16);break;
    case 4:graphics.DrawPolygon(pen,new[]{new Point(10,2),new Point(18,6),new Point(18,14),new Point(10,18),new Point(2,14),new Point(2,6)});graphics.DrawLines(pen,new[]{new Point(2,6),new Point(10,10),new Point(18,6)});graphics.DrawLine(pen,10,10,10,18);graphics.DrawLine(pen,6,4,14,8);break;
    case 3:graphics.DrawRectangle(pen,2,4,14,12);graphics.DrawLine(pen,5,7,12,7);graphics.DrawLine(pen,9,13,18,13);graphics.DrawLine(pen,15,10,18,13);graphics.DrawLine(pen,15,16,18,13);break;
    case 5:graphics.DrawRectangle(pen,4,2,12,16);for(int a=4;a<12;a+=3)graphics.DrawLine(pen,8,a,10,a);graphics.DrawRectangle(pen,8,12,3,3);break;
    case 6:graphics.DrawRectangle(pen,3,3,11,13);graphics.DrawRectangle(pen,6,6,11,12);graphics.DrawLine(pen,9,10,14,10);break;
    case 7:graphics.DrawPolygon(pen,new[]{new Point(10,1),new Point(17,4),new Point(16,13),new Point(10,18),new Point(4,13),new Point(3,4)});graphics.DrawEllipse(pen,8,6,4,4);graphics.DrawLine(pen,10,10,10,13);break;
    case 8:graphics.DrawRectangle(pen,4,6,12,12);graphics.DrawLine(pen,2,5,18,5);graphics.DrawLine(pen,7,2,13,2);graphics.DrawLine(pen,8,10,12,14);graphics.DrawLine(pen,12,10,8,14);break;
    case 9:graphics.DrawRectangle(pen,2,3,16,13);graphics.DrawLine(pen,2,7,18,7);graphics.DrawLine(pen,8,13,14,9);break;
    case 10:graphics.DrawRectangle(pen,2,4,16,12);graphics.DrawLine(pen,6,18,14,18);graphics.DrawArc(pen,7,6,6,6,-50,280);graphics.DrawLine(pen,10,5,10,8);break;
    default:graphics.DrawRectangle(pen,3,2,14,16);for(int a=6;a<16;a+=4)graphics.DrawLine(pen,6,a,14,a);break;
   }
  }graphics.Restore(state);
 }
}

}
