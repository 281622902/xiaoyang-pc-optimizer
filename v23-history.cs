using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
partial class PageProbe {
 static partial void History(){Only(11);Btn("一键扫描").PerformClick();Idle();Go(11);
  var list=(ListBox)F(form,"history");Call(form,"Record","本次界面验收 · 专用样本");Check(list.DrawMode==DrawMode.OwnerDrawFixed&&list.Items.Count>0,"actual history icon rows");list.SelectedIndex=0;
  Cursor.Position=list.PointToScreen(new Point(4,8));Pump(60);Hover((Control)F(form,"status"));Check(list.SelectedIndex==0,"selection survives leave");
  using(var pic=Frame()){using(var g=Graphics.FromImage(pic))g.FillRectangle(Brushes.White,224,122,pic.Width-240,pic.Height-162);pic.Save(Path.Combine(shots,"13-操作记录.png"));}
  Btn("读取历史记录").PerformClick();Idle();var note=(Label)((System.Collections.IDictionary)F(form,"notes"))[11];Check(note.Text.Contains(list.Items.Count+" 条"),"reloaded history count matches dashboard");}
}