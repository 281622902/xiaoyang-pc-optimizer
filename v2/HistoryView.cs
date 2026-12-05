using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 void OperationHistory(int page,string title,params string[] terms){
  Run(ct=>{var records=ReadRoundHistory(ct).Where(r=>terms.Any(term=>r.Name.Contains(term))).Select(r=>r.Name).ToList();
   UI(()=>{var parent=pages[page].Panel;var overlay=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(12)};var layout=Grid(1,3);layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));overlay.Controls.Add(layout);layout.Controls.Add(Caption(title,18));layout.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,Text=records.Count==0?"暂无相应操作记录":String.Join(Environment.NewLine,records)});var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};bar.Controls.Add(Act("返回结果",()=>overlay.Dispose()));if((page==3||page==4)&&HasPendingMoves())bar.Controls.Add(Act("恢复中断任务",()=>{overlay.Dispose();Go(3);Recover();}));layout.Controls.Add(bar);parent.Controls.Add(overlay);overlay.BringToFront();});},true);
 }
 void StyleHistory(){
  int hovered=-1;history.DrawMode=DrawMode.OwnerDrawFixed;history.ItemHeight=Math.Max(23,Font.Height+7);
  history.DrawItem+=(s,e)=>{if(e.Index<0||e.Index>=history.Items.Count)return;bool selected=(e.State&DrawItemState.Selected)!=0;
   using(var fill=new SolidBrush(selected?Green:e.Index==hovered?Light:history.BackColor))e.Graphics.FillRectangle(fill,e.Bounds);
   PaintMenuGlyph(e.Graphics,11,e.Bounds.Left+4,e.Bounds.Top+3,16,false);
   var r=new Rectangle(e.Bounds.Left+26,e.Bounds.Top,Math.Max(e.Bounds.Width-26,history.HorizontalExtent),e.Bounds.Height);
   TextRenderer.DrawText(e.Graphics,Convert.ToString(history.Items[e.Index]),history.Font,r,selected?Color.White:Dark,TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
   if(selected)e.DrawFocusRectangle();};
  Action<int> track=i=>{if(i==hovered)return;int old=hovered;hovered=i;if(old>=0&&old<history.Items.Count)history.Invalidate(history.GetItemRectangle(old));if(i>=0&&i<history.Items.Count)history.Invalidate(history.GetItemRectangle(i));};
  history.MouseMove+=(s,e)=>track(history.IndexFromPoint(e.Location));history.MouseLeave+=(s,e)=>track(-1);
 }
 void MeasureHistory(string item){int width=TextRenderer.MeasureText(item,history.Font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width+32;if(width>history.HorizontalExtent)history.HorizontalExtent=width;}
}
}
