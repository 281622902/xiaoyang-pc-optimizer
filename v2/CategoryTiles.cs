using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.IO;
namespace DiskKeeper {
partial class Desktop {
 Button cleanPreview,cleanBack;
 void MakeCleanHeader(TableLayoutPanel layout,FlowLayoutPanel title,WorkspacePage v){
  layout.Controls.Remove(title);var header=Grid(2,1);header.AutoSize=true;header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));layout.Controls.Add(header,0,0);cleanDiskLabel.Padding=new Padding(1,7,2,2);header.Controls.Add(title,0,0);
  var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};header.Controls.Add(actions,1,0);
  cleanBack=Act("分类总览",Overview);cleanBack.Visible=false;actions.Controls.Add(cleanBack);actions.Controls.Add(Act("重新扫描",()=>ScanMany(new[]{1})));
  var menu=new ContextMenuStrip();var more=Act("更多",()=>{});more.Click+=(o,e)=>{if(job==null)menu.Show(more,0,more.Height);};actions.Controls.Add(more);
  Action<string,Action> item=(name,action)=>menu.Items.Add(name,null,(o,e)=>{if(job==null)try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}});
  item("空间分析",()=>Space(Scope(1)??@"C:\"));item("文件归属",()=>{var f=Selected(1);if(f!=null&&File.Exists(f.Path))ShowEvidence(f.Path);else MessageBox.Show(this,"请先在来源明细中选择文件。",Text);});
  cleanPreview=Act("预览勾选项",()=>Prepare(1),true);cleanPreview.Enabled=false;actions.Controls.Add(cleanPreview);v.Tools.Visible=false;more.Disposed+=(o,e)=>menu.Dispose();
 }
 void SizeSourceRow(FlowLayoutPanel row){
  int width=Math.Max(150,categoryHost.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-12);int cols=Math.Max(1,Math.Min(6,width/Math.Max(96,Font.Height*6)));row.MaximumSize=new Size(width,0);
  foreach(Control tile in row.Controls)tile.Width=width/cols-tile.Margin.Horizontal;
 }
 Panel categoryHost;FlowLayoutPanel tileOverview;SplitContainer drill;bool overviewShown=true;
 readonly Dictionary<string,Bitmap> marks=new Dictionary<string,Bitmap>();
 Bitmap SourceIcon(string source,string family){
  string key=IconProduct(source??family);int diameter=IconPixels(SourceInk+4);string cacheKey=key+"|"+diameter;Bitmap img;if(marks.TryGetValue(cacheKey,out img))return img;
  img=InstalledIcon(key);if(img!=null)realIcons.Add(key);
  if(img==null){var glyph=key.Contains("网易云")?"♫":key.Contains("QQ")?"Q":key.Contains("百度")?"云":key.Contains(".NET")?".N":key.Contains("DirectX")?"DX":family=="临时文件"?"T":family=="缓存文件"?"C":family=="虚拟内存"?"VM":family=="备份文件"?"B":family=="应用程序"?"A":family=="系统相关"?"W":family=="回收站"?"R":family=="个人文件"?"P":"?";
   img=new Bitmap(32,32);using(var g=Graphics.FromImage(img))using(var brush=new SolidBrush(key.Contains("网易云")?Color.IndianRed:key.Contains("QQ")?Color.FromArgb(50,106,133):key.Contains("百度")?Color.FromArgb(55,119,212):key.Contains(".NET")?Color.FromArgb(112,89,183):family=="缓存文件"?Color.SteelBlue:family=="临时文件"?Color.DarkGoldenrod:family=="系统相关"?Color.SlateBlue:Green))using(var font=new Font("Segoe UI",10,FontStyle.Bold)){
    g.FillEllipse(brush,1,1,30,30);TextRenderer.DrawText(g,glyph,font,new Rectangle(0,0,32,32),Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);}}
  using(img){return marks[cacheKey]=FitIcon(img,diameter,IconPixels(SourceInk));}
 }
 void Overview(){if(tileOverview==null)return;overviewShown=true;pages[1].Tools.Visible=false;if(cleanBack!=null)cleanBack.Visible=false;tileOverview.Show();tileOverview.BringToFront();}
 void Drill(TreeNode n){overviewShown=false;if(cleanBack!=null)cleanBack.Visible=true;tileOverview.Hide();drill.BringToFront();cleanTree.SelectedNode=n;ShowSection(n.Tag as CleanSection);}
 CheckBox SelectionBox(string name,List<Finding> files,bool heading){
  int checkedCount=files.Count(f=>f.Marked);
  var box=new CheckBox{ThreeState=true,AutoCheck=false,AutoSize=heading,Anchor=AnchorStyles.Left,AccessibleName=name+" 勾选",Text=heading?name:"",Enabled=files.Count>0,
   CheckState=checkedCount==0?CheckState.Unchecked:checkedCount==files.Count?CheckState.Checked:CheckState.Indeterminate};
  if(heading){box.Font=new Font(Font,FontStyle.Bold);box.Margin=new Padding(5,9,4,2);}else {box.Margin=Padding.Empty;box.Size=new Size(21,24);box.AccessibleDescription=files.Count>0?"切换该来源所有可处理文件":"当前来源只读或无可选文件";}
  box.Click+=(o,e)=>{bool choose=files.Any(f=>!f.Marked);foreach(var f in files){f.Marked=choose;RememberChoice(f);}Render(pages[1]);RefreshMarks();};
  tips.SetToolTip(box,files.Count>0?"切换本组可处理文件的勾选":"只读或单独管理，不能加入普通清理");return box;
 }
 void DrawTiles(){
  if(tileOverview==null)return;tileOverview.SuspendLayout();try{while(tileOverview.Controls.Count>0)tileOverview.Controls[0].Dispose();
   if(cleanTree.Nodes.Count>0)tileOverview.Controls.Add(SelectionBox("全部可处理项",pages[1].Rows,true));
   foreach(TreeNode category in cleanTree.Nodes){if(category.Nodes.Count==0)continue;
    var heading=SelectionBox(category.Text,((CleanSection)category.Tag).Files,true);tileOverview.Controls.Add(heading);
    var row=new FlowLayoutPanel{Width=Math.Max(260,categoryHost.ClientSize.Width-28),AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=true,Margin=Padding.Empty};row.MaximumSize=new Size(row.Width,0);tileOverview.Controls.Add(row);
    foreach(TreeNode c in category.Nodes){TreeNode leaf=c;var s=(CleanSection)c.Tag;int line=Font.Height+4,diameter=IconPixels(SourceInk+4);
     var b=new TableLayoutPanel{ColumnCount=3,RowCount=3,Width=Math.Max(146,Font.Height*9),Height=diameter+line*2+12,BackColor=Color.FromArgb(249,252,251),Cursor=Cursors.Hand,Padding=new Padding(4),Margin=new Padding(3)};
     b.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));b.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,diameter));b.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
     b.RowStyles.Add(new RowStyle(SizeType.Absolute,diameter));for(int j=1;j<3;j++)b.RowStyles.Add(new RowStyle(SizeType.Percent,50));
     var icon=new PictureBox{Image=SourceIcon(s.Source,s.Group),SizeMode=PictureBoxSizeMode.Zoom,Dock=DockStyle.Fill,Margin=Padding.Empty};b.Controls.Add(icon,1,0);
     var mark=SelectionBox(s.Source,s.Files,false);mark.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;b.Controls.Add(mark,2,0);
     var name=new Label{Text=s.Source,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};b.Controls.Add(name,0,1);b.SetColumnSpan(name,3);
     bool eligible=s.Files.Count>0;
     string amount=eligible?Core.Bytes(s.Files.Sum(f=>f.Size)):s.Bytes.HasValue?Core.Bytes(s.Bytes.Value):s.Measure??"未统计";
     Control value=eligible?(Control)new BadgeLabel{Text=amount,AccessibleName=s.Source+" 可清理容量",BackColor=Color.FromArgb(195,48,60),ForeColor=Color.White,Anchor=AnchorStyles.None,Width=TextRenderer.MeasureText(amount,Font).Width+14,Height=line,Margin=Padding.Empty}:new Label{Text=amount,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Color.DimGray,AutoEllipsis=true};
     b.Controls.Add(value,0,2);b.SetColumnSpan(value,3);
     foreach(Control clickTarget in b.Controls.Cast<Control>().Where(ctrl=>ctrl!=mark).Concat(new Control[]{b})){clickTarget.Click+=(o,e)=>Drill(leaf);tips.SetToolTip(clickTarget,c.Text+"\n"+s.Caption+"\n图标："+(realIcons.Contains(IconProduct(s.Source??s.Group))?"本机已安装程序":"分类后备图标"));}
     TrackCard(b);row.Controls.Add(b);}SizeSourceRow(row);
   }
  }finally{tileOverview.ResumeLayout();}if(overviewShown)Overview();
 }
}
}


