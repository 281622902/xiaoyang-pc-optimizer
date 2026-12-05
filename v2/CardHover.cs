using System.Drawing;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 void WireHomeCard(TableLayoutPanel card,CheckBox selection,Label note,int id){
  TrackCard(card);
  System.EventHandler toggle=(s,e)=>{if(job==null&&selection.Enabled)OpenCard(id);};
  card.Cursor=Cursors.Hand;note.Click+=toggle;card.Click+=toggle;
 }
 void TrackCard(TableLayoutPanel card){
  bool hover=false;
  System.EventHandler track=(s,e)=>{
   bool inside=card.RectangleToScreen(card.ClientRectangle).Contains(Cursor.Position);
   if(inside!=hover){hover=inside;card.Invalidate();}
  };
  card.MouseEnter+=track;card.MouseLeave+=track;
  foreach(Control child in card.Controls){child.MouseEnter+=track;child.MouseLeave+=track;}
  card.Paint+=(s,e)=>{var r=card.ClientRectangle;if(r.Width<3||r.Height<3)return;
   using(var outline=new System.Drawing.Drawing2D.GraphicsPath())using(var pen=new Pen(hover?Green:Color.FromArgb(214,229,223),hover?2f:1f)){
    float x=hover?1.5f:0.5f,y=x,w=r.Width-2*x,h=r.Height-2*y,d=6;
    outline.AddArc(x,y,d,d,180,90);outline.AddArc(x+w-d,y,d,d,270,90);outline.AddArc(x+w-d,y+h-d,d,d,0,90);outline.AddArc(x,y+h-d,d,d,90,90);outline.CloseFigure();e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;e.Graphics.DrawPath(pen,outline);
   }
  };
 }
}
}