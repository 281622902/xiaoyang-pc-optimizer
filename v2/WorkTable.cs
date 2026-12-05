using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop {
 readonly HashSet<string> openTypes=new HashSet<string>();
 readonly Dictionary<string,int> visibleFiles=new Dictionary<string,int>();
 readonly Dictionary<string,Image> workIcons=new Dictionary<string,Image>();
 Label softwareTarget;
 string softwareFolder;
 static bool GroupedTable(int page){return page==2||page==3||page==6||page==7||page==9;}
 static bool CanMarkRow(int page,Finding f){return page==2||page==7?f.Plan!=null:page==9?f.Category!="已启用规则":page!=10;}
 static bool UsesWorkTable(int page){return page>=2&&page<=10;}
 Control MoveFooter(int page,WorkspacePage v){
  var box=Grid(2,2);box.RowStyles.Add(new RowStyle(SizeType.Percent,100));box.RowStyles.Add(new RowStyle(SizeType.AutoSize));box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));box.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
  box.Controls.Add(v.Detail,0,0);box.SetColumnSpan(v.Detail,2);
  var target=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Text="搬家到：尚未选择"};
  if(page==3)moveTarget=target;else softwareTarget=target;
  var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};box.Controls.Add(buttons,1,1);Button options=null;options=Act("更多",()=>MoveOptions(page,options));buttons.Controls.Add(options);box.Controls.Add(target,0,1);buttons.Controls.Add(Act("选择其他位置",()=>{var dest=Pick("选择搬家目标目录");if(dest==null)return;if(page==3)SetMoveDestination(dest);else SetSoftwareFolder(dest);}));buttons.Controls.Add(Act("搬家记录",()=>OperationHistory(page,"搬家记录","归档","迁移任务","已核实位置")));return box;
 }
 sealed class BufferedWorkTable:DataGridView{public BufferedWorkTable(){DoubleBuffered=true;}}
 DataGridView BuildWorkTable(int page,WorkspacePage v){
  var t=new BufferedWorkTable{Dock=DockStyle.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,MultiSelect=false,ReadOnly=true,AutoGenerateColumns=false,EnableHeadersVisualStyles=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,CellBorderStyle=DataGridViewCellBorderStyle.None,GridColor=Color.FromArgb(238,242,241),ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None};
  v.Table=t;t.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(239,244,245);t.ColumnHeadersHeight=32;t.RowTemplate.Height=GroupedTable(page)?33:page==8?46:66;
  t.DefaultCellStyle.SelectionBackColor=Color.FromArgb(225,243,237);t.DefaultCellStyle.SelectionForeColor=Dark;t.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
  t.Columns.Add(new DataGridViewCheckBoxColumn{HeaderText="选",Width=32,ThreeState=true,TrueValue=CheckState.Checked,FalseValue=CheckState.Unchecked,IndeterminateValue=CheckState.Indeterminate});
  t.Columns.Add(new DataGridViewImageColumn{HeaderText="",Width=IconPixels(RowInk+8),ImageLayout=DataGridViewImageCellLayout.Normal});
  t.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=GroupedTable(page)?"分类 / 名称":page==10?"启动项目":"软件 / 文件",AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill,MinimumWidth=82});
  t.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=page==9?"次数 / 数量":page==7?"记录 / 大小":page==10?"系统状态":page==2||page==3||page==6?"大小":page==5?"涉及大小":"登记大小",Width=page==10?136:88});
  t.Columns[3].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
  t.Columns[3].DefaultCellStyle.Padding=new Padding(0,0,6,0);
  t.Columns[3].HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleRight;
  if(page==10){t.Columns[3].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;t.Columns[3].HeaderCell.Style.Alignment=DataGridViewContentAlignment.MiddleLeft;}
  t.Columns.Add(new DataGridViewButtonColumn{HeaderText="操作",Width=104,FlatStyle=FlatStyle.Flat});
  if(page==8){var date=new DataGridViewTextBoxColumn{HeaderText="安装时间 ↕",Width=105};t.Columns.Add(date);t.Columns[4].DisplayIndex=5;t.ColumnHeaderMouseClick+=(o,e)=>{if(e.ColumnIndex==5){dateDirection=dateDirection==1?-1:1;date.HeaderText=dateDirection==1?"安装时间 ↑":"安装时间 ↓";Render(v);}};}
  if(page==5){t.Columns[3].HeaderText="压缩前大小";var after=new DataGridViewTextBoxColumn{HeaderText="本次压后",Width=83};t.Columns.Add(after);t.Columns[4].DisplayIndex=5;}
  if(page==10){t.Columns[0].Visible=false;t.Columns[3].HeaderText="启用配置 / 条件";t.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="服务运行态",Width=82});t.Columns[4].DisplayIndex=5;}
  if(page==9){t.Columns[2].HeaderText="来源";t.Columns[3].HeaderText="拦截次数";t.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="弹窗位置",Width=120});t.Columns[5].DisplayIndex=3;}
  if(page==10)t.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="位置",Width=54});
  foreach(DataGridViewColumn col in t.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
  t.CellMouseEnter+=(s,e)=>{if(e.RowIndex>=0)t.Rows[e.RowIndex].DefaultCellStyle.BackColor=Light;};t.CellMouseLeave+=(s,e)=>{if(e.RowIndex>=0&&e.RowIndex<t.Rows.Count)t.Rows[e.RowIndex].DefaultCellStyle.BackColor=Color.Empty;};
  Action<DataGridViewCellMouseEventArgs> refreshButton=e=>{if(e.RowIndex>=0&&e.ColumnIndex==4)t.InvalidateCell(4,e.RowIndex);};t.CellMouseDown+=(s,e)=>refreshButton(e);t.CellMouseUp+=(s,e)=>refreshButton(e);t.CellPainting+=(sender,ev)=>{if(ev.RowIndex>=0){ev.AdvancedBorderStyle.All=DataGridViewAdvancedCellBorderStyle.None;}PaintWorkButton(t,ev);if(ev.RowIndex>=0&&!ev.Handled){ev.Paint(ev.ClipBounds,DataGridViewPaintParts.All & ~DataGridViewPaintParts.Border);ev.Handled=true;}if(ev.RowIndex>=0){using(var pen=new Pen(page==10&&ev.RowIndex==t.HitTest(t.PointToClient(Cursor.Position).X,t.PointToClient(Cursor.Position).Y).RowIndex?Green:t.GridColor))ev.Graphics.DrawLine(pen,ev.CellBounds.Left,ev.CellBounds.Bottom-1,ev.CellBounds.Right,ev.CellBounds.Bottom-1);}};
  t.SelectionChanged+=(s,e)=>{if(v.Filling||v.Detail==null)return;var f=Selected(page);if(f!=null)v.Detail.Text=f.Detail+Environment.NewLine+f.Path;UpdatePageActions(page);};
  t.CellClick+=(s,e)=>{if(e.RowIndex<0||job!=null)return;try{WorkAction(page,t.Rows[e.RowIndex],e.ColumnIndex);}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}};
  if(!GroupedTable(page))t.Scroll+=(sender,ev)=>{if(ev.ScrollOrientation!=ScrollOrientation.VerticalScroll||v.Filling||v.AppendQueued||v.DisplayRows==null||t.Rows.Count>=v.DisplayRows.Count||t.FirstDisplayedScrollingRowIndex+t.DisplayedRowCount(false)<t.Rows.Count-3)return;
   v.AppendQueued=true;t.BeginInvoke((Action)(()=>{v.AppendQueued=false;if(t.IsDisposed||v.DisplayRows==null)return;int start=t.Rows.Count;foreach(var row in v.DisplayRows.Skip(start).Take(PageSize))AddWorkRow(t,page,row);}));};
  return t;
 }
 void PaintWorkButton(DataGridView t,DataGridViewCellPaintingEventArgs e){
  if(e.RowIndex<0)return;if(e.ColumnIndex==6&&t.Rows[e.RowIndex].Tag is Finding){var locateRow=t.Rows[e.RowIndex];bool hover=locateRow.Selected||t.HitTest(t.PointToClient(Cursor.Position).X,t.PointToClient(Cursor.Position).Y).RowIndex==e.RowIndex;if(hover&&StartupFile((Finding)locateRow.Tag)!=null){e.PaintBackground(e.ClipBounds,true);int left=e.CellBounds.Left+(e.CellBounds.Width-18)/2,top=e.CellBounds.Top+(e.CellBounds.Height-14)/2;using(var pen=new Pen(Green,1.6f)){e.Graphics.DrawPolygon(pen,new[]{new Point(left,top),new Point(left+6,top),new Point(left+8,top+3),new Point(left+17,top+3),new Point(left+17,top+13),new Point(left,top+13)});}e.Handled=true;}return;}if(e.Value==null)return;
  if(e.ColumnIndex==0&&t.Rows[e.RowIndex].Cells[0] is DataGridViewCheckBoxCell){e.PaintBackground(e.ClipBounds,true);int side=Math.Max(15,t.Font.Height);var box=new Rectangle(e.CellBounds.X+(e.CellBounds.Width-side)/2,e.CellBounds.Y+(e.CellBounds.Height-side)/2,side,side);var state=(CheckState)e.Value;using(var brush=new SolidBrush(state==CheckState.Unchecked?Color.White:Green))e.Graphics.FillRectangle(brush,box);using(var pen=new Pen(state==CheckState.Unchecked?Color.FromArgb(129,151,153):Green))e.Graphics.DrawRectangle(pen,box);if(state!=CheckState.Unchecked){using(var mark=new Pen(Color.White,2)){if(state==CheckState.Indeterminate)e.Graphics.DrawLine(mark,box.X+3,box.Y+side/2,box.Right-3,box.Y+side/2);else e.Graphics.DrawLines(mark,new[]{new Point(box.X+3,box.Y+side/2),new Point(box.X+side/2-1,box.Bottom-4),new Point(box.Right-3,box.Y+3)});}}e.Handled=true;return;}if(e.ColumnIndex!=4)return;
  e.PaintBackground(e.ClipBounds,true);var tag=t.Rows[e.RowIndex].Tag;bool action=tag is Finding&&new[]{"立即搬家","立即压缩","卸载","启用","禁用","设置拦截","停止并恢复"}.Contains(Convert.ToString(e.Value));
  if(tag is Finding&&((Finding)tag).Value is PopupRules.Item){bool on=Convert.ToString(e.Value)=="停止并恢复";var track=new Rectangle(e.CellBounds.Left+(e.CellBounds.Width-36)/2,e.CellBounds.Top+(e.CellBounds.Height-18)/2,36,18);using(var shape=RoundedButton.Shape(track))using(var brush=new SolidBrush(on?Green:Color.Gray)){e.Graphics.FillPath(brush,shape);e.Graphics.FillEllipse(Brushes.White,track.Left+(on?19:2),track.Top+2,14,14);}e.Handled=true;return;}
  int h=Math.Min(e.CellBounds.Height-4,t.Font.Height+14),w=Math.Min(e.CellBounds.Width-6,Math.Max(action?90:0,TextRenderer.MeasureText(Convert.ToString(e.Value),t.Font).Width+16));
  var r=new Rectangle(e.CellBounds.X+(e.CellBounds.Width-w)/2,e.CellBounds.Y+(e.CellBounds.Height-h)/2,w,h);
  var mouse=t.PointToClient(Cursor.Position);bool over=r.Contains(mouse);Color fill=!t.Enabled?SystemColors.Control:action?(over?(Control.MouseButtons==MouseButtons.Left?Color.FromArgb(11,91,76):Color.FromArgb(20,138,113)):Green):(over?Color.FromArgb(211,235,223):Color.FromArgb(235,245,240));if(w>1&&h>1){using(var shape=RoundedButton.Shape(r))using(var brush=new SolidBrush(fill)){e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;e.Graphics.FillPath(brush,shape);}if(t.Focused&&t.CurrentCellAddress==new Point(e.ColumnIndex,e.RowIndex)){using(var inner=RoundedButton.Shape(Rectangle.Inflate(r,-3,-3)))using(var pen=new Pen(action?Color.White:Green){DashStyle=System.Drawing.Drawing2D.DashStyle.Dot})e.Graphics.DrawPath(pen,inner);}}
  TextRenderer.DrawText(e.Graphics,Convert.ToString(e.Value),t.Font,r,!t.Enabled?SystemColors.GrayText:action?Color.White:Green,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);e.Handled=true;
 }
 Image WorkIcon(int page,Finding f,string group){if(page==9&&f!=null)f.IconPath=f.Path;
  if(page==6)group=null; // All duplicate groups share the module glyph.
  string ext=f==null||page==6?null:Path.GetExtension(f.Path??"");bool app=f!=null&&(f.Value is Installed||f.Value is CompressionGroup||page==10);
  string product=app?f.Name:f!=null&&f.Value is BrowserCounts?(f.Name.StartsWith("Google")?"Google Chrome":"Microsoft Edge"):null;
  int ink=IconPixels(f==null?InlineInk:RowInk);string key=page+"|"+ink+"|"+((f==null?null:f.IconPath)??product??group??ext??"");Image img;if(workIcons.TryGetValue(key,out img))return img;
  Bitmap portable=null;if(f!=null&&f.Category==PortableKind){try{using(var ico=Icon.ExtractAssociatedIcon(f.Path))if(ico!=null)portable=ico.ToBitmap();}catch(IOException){}}
  string typeExt=group=="压缩包"?".zip":group=="安装包"?".msi":group=="视频"?".mp4":group=="图片"?".png":group=="文档"?".txt":group=="音频"?".wav":null;
  using(var raw=portable??(f==null?null:LocalExecutableIcon(f.IconPath))??(typeExt!=null?ExtensionIcon(typeExt):null)??(product!=null?InstalledIcon(product):!String.IsNullOrWhiteSpace(ext)&&page==3?ExtensionIcon(ext):null)??(app?ComputerIcon():PageGlyph(page))){img=FitIcon(raw,ink+4,ink);}return workIcons[key]=img;
 }
 sealed class FileTypeLine {public string Name;public List<Finding> Files;public bool More;public int MemberOffset;}
 void FillWorkTable(int page,WorkspacePage v,List<Finding> matches){
  if(page==8&&dateDirection!=0){var ordered=matches.OrderBy(r=>InstallDay(r)==DateTime.MinValue);matches=(dateDirection==1?ordered.ThenBy(InstallDay):ordered.ThenByDescending(InstallDay)).ToList();}var t=v.Table;v.Filling=true;t.SuspendLayout();try{
   t.Rows.Clear();bool grouped=GroupedTable(page);bool paged=false;v.DisplayRows=grouped?null:matches;if(page!=6)v.Offset=0;
   v.Prev.Visible=v.Next.Visible=paged;v.Prev.Enabled=v.Offset>0;v.Next.Enabled=v.Offset+PageSize<matches.Count;
   if(grouped){
    var order=new[]{"压缩包","安装包","视频","文档","图片","音频","其他"};
    var groupedRows=matches.ToLookup(x=>page==7?PrivacyGroup(x):page==6&&x.Plan!=null?x.Plan.Other:page==9&&x.Value is PopupRules.Item?Path.GetFileName(x.Path)+" · "+x.Category:x.Category);var keys=page==7?PrivacyGroups.AsEnumerable():groupedRows.Select(g=>g.Key).OrderBy(key=>{var ix=Array.IndexOf(order,key);return ix<0?99:ix;});
    if(page==6){
     int count=groupedRows.Count;
     v.Offset=Math.Min(v.Offset,Math.Max(0,(count-1)/DuplicateGroupBatch*DuplicateGroupBatch));
     v.Prev.Visible=v.Next.Visible=count>DuplicateGroupBatch;
     v.Prev.Enabled=v.Offset>0;v.Next.Enabled=v.Offset+DuplicateGroupBatch<count;
     keys=groupedRows.Select(g=>g.Key).Skip(v.Offset).Take(DuplicateGroupBatch);
    }
    foreach(var key in keys){var g=groupedRows[key];
     var files=g.ToList();var type=new FileTypeLine{Name=key,Files=files};var eligible=files.Where(f=>CanMarkRow(page,f)).ToList();int count=eligible.Count(f=>f.Marked);bool open=openTypes.Contains(page+"|"+key);
     int n=t.Rows.Add(count==0?CheckState.Unchecked:count==eligible.Count?CheckState.Checked:CheckState.Indeterminate,WorkIcon(page,page==9?files.FirstOrDefault():null,key),page==7?key:page==6?"保留 "+Path.GetFileName(key)+"　·　"+files.Count+" 个副本":key+(key=="视频"?"文件":"")+"　"+files.Count+" 项",page==9?files.Sum(f=>((PopupRules.Item)f.Value).Hits)+" 次":page==7?(key=="高危隐私"?"未评估":PrivacyCount(files)+" 条")+(files.Any(f=>f.Value is BrowserCounts&&!((BrowserCounts)f.Value).Measured)?" · 部分未读":""):Core.Bytes(files.Where(f=>f.Size>=0).Sum(f=>f.Size)),files.Count==0?(key=="高危隐私"?"未提供检测":"无记录"):open?"收起  ▴":"展开  ▾");var r=t.Rows[n];r.Tag=type;r.Cells[2].Style.ForeColor=Color.FromArgb(17,92,79);r.Cells[2].Style.Padding=new Padding(4,0,0,0);if(eligible.Count==0)LockCheck(r);r.Cells[3].Style.ForeColor=Color.Firebrick;
     if(!open)continue;
     if(page==6){
      int start;visibleFiles.TryGetValue("6|"+key,out start);
      start=Math.Min(start,Math.Max(0,(files.Count-1)/DuplicateMemberBatch*DuplicateMemberBatch));
      if(start>0)DuplicateMemberButton(t,type,start-DuplicateMemberBatch,"上一批副本");
      foreach(var file in files.Skip(start).Take(DuplicateMemberBatch))AddWorkRow(t,6,file);
      if(start+DuplicateMemberBatch<files.Count)DuplicateMemberButton(t,type,start+DuplicateMemberBatch,"下一批副本");
      continue;
     }
     int limit;if(!visibleFiles.TryGetValue(page+"|"+key,out limit))limit=PageSize;
     foreach(var f in files.Take(limit))AddWorkRow(t,page,f);
     if(files.Count>limit){n=t.Rows.Add(CheckState.Unchecked,WorkIcon(page,null,key),"尚有 "+(files.Count-limit)+" 项","","显示更多");t.Rows[n].Tag=new FileTypeLine{Name=key,Files=files,More=true};}
    }
   }else foreach(var row in matches.Skip(v.Offset).Take(PageSize))AddWorkRow(t,page,row);
   t.ClearSelection();
  }finally{t.ResumeLayout();v.Filling=false;}
  v.ResultCaption="共 "+v.Rows.Count+" 项　·　匹配 "+matches.Count+" 项　·　已勾选 "+v.Rows.Count(f=>f.Marked)+" 项";if(page==10)v.ResultCaption="当前 "+matches.Count+" 项　·　已启用 "+matches.Count(f=>(f.StartupState??"").StartsWith("已启用"))+" 项";v.Summary.Text=v.ResultCaption;UpdatePageActions(page);
 }
 void AddWorkRow(DataGridView t,int page,Finding f){
  bool? enabled=page==10?SwitchState(f):null;
  string operation=page==2?"查看用途":page==7?(f.Value is BrowserCounts?"查看条数":"查看影响"):page==9?(f.Category=="已启用规则"?"停止并恢复":"设置拦截"):page==4?"立即搬家":page==5?"立即压缩":page==8?"卸载":page==10?(enabled.HasValue?(enabled.Value?"禁用":"启用"):"查看详情"):"查看位置";
  string label=GroupedTable(page)?"    "+f.Name:f.Name+Environment.NewLine+(page==4||page==5&&f.Value is CompressionGroup?(String.IsNullOrWhiteSpace(f.Path)?"安装目录未登记":f.Path):page==8&&f.Value is Installed?(((Installed)f.Value).Publisher??"发布者未知"):page==10?(SwitchState(f).HasValue?f.Category:StartupReason(f)):f.Value is CompressionGroup?"压缩前 · "+((CompressionGroup)f.Value).Count+" 个文件":"普通文件");
  int n=t.Rows.Add(f.Marked?CheckState.Checked:CheckState.Unchecked,WorkIcon(page,f,null),label,page==9?(((PopupRules.Item)f.Value).Hits+" 次"):f.Value is BrowserCounts?(((BrowserCounts)f.Value).Measured?PrivacyCount(new[]{f})+" 条":"未核实"):page==10?f.StartupState:f.Size<0?"未知":Core.Bytes(f.Size),operation);var row=t.Rows[n];row.Tag=f;if(page==9){var popup=(PopupRules.Item)f.Value;row.Cells[5].Value=popup.Position??"尚未观测";}if(page==10){row.Cells[6].Value="";row.Cells[6].ToolTipText=StartupFile(f)??"没有可定位的本机文件";}if(page==8){var day=InstallDay(f);row.Cells[5].Value=day==DateTime.MinValue?"未知":day.ToString("yyyy-MM-dd");}if(page==10){row.Cells[5].Value=f.Category=="Windows 服务"?(f.RuntimeState??"未读"):"—";row.Cells[3].ToolTipText=f.Detail;}if(page==5){long measured;row.Cells[5].Value=compressedFootprints.TryGetValue(f.Path,out measured)&&measured>=0?Core.Bytes(measured):"待实测";row.Cells[5].ToolTipText="最近一次处理成功的文件在此目录内的物理占用，见压缩记录";}if(!CanMarkRow(page,f))LockCheck(row);row.Cells[2].ToolTipText=f.Name+Environment.NewLine+(page==10?f.Detail+Environment.NewLine:"")+f.Path;row.Cells[3].Style.ForeColor=page==10?(f.StartupState.StartsWith("已启用")?Green:Color.DimGray):Color.Firebrick;row.Cells[4].ToolTipText=operation+" · "+f.Name;
 }
 static void LockCheck(DataGridViewRow row){row.Cells[0]=new DataGridViewTextBoxCell{Value="—",ToolTipText="仅供查看或单独管理"};}
 const int DuplicateGroupBatch=64,DuplicateMemberBatch=64;
 void DuplicateMemberButton(DataGridView table,FileTypeLine group,int offset,string caption){
  int index=table.Rows.Add(CheckState.Unchecked,WorkIcon(6,null,null),"副本 "+(offset+1)+" 起","",caption);
  var row=table.Rows[index];row.Tag=new FileTypeLine{Name=group.Name,Files=group.Files,More=true,MemberOffset=offset};LockCheck(row);
 }
 void WorkAction(int page,DataGridViewRow row,int col){
  var v=pages[page];var type=row.Tag as FileTypeLine;var file=row.Tag as Finding;
  if(col==0){if(type!=null){if(type.More)return;var eligible=type.Files.Where(f=>CanMarkRow(page,f)).ToList();bool mark=eligible.Any(f=>!f.Marked);foreach(var f in eligible)f.Marked=mark;}else if(file!=null&&CanMarkRow(page,file))file.Marked=!file.Marked;else return;
   int start=v.Table.FirstDisplayedScrollingRowIndex;Render(v);if(start>=0&&start<v.Table.Rows.Count)v.Table.FirstDisplayedScrollingRowIndex=start;return;}
  if(page==10&&col==6&&file!=null){var path=StartupFile(file);if(path!=null)System.Diagnostics.Process.Start("explorer.exe","/select,\""+path+"\"");else v.Detail.Text="没有可定位的本机文件。"+file.Detail;return;}if(col!=4)return;
  if(type!=null){if(type.Files.Count==0)return;string key=page+"|"+type.Name;if(type.More&&page==6){visibleFiles[key]=type.MemberOffset;}else if(type.More){int current;visibleFiles.TryGetValue(key,out current);visibleFiles[key]=Math.Max(current,PageSize)+PageSize;}else if(!openTypes.Add(key))openTypes.Remove(key);Render(v);return;}
  if(file==null)return;if(page==9){var target=(PopupRules.Item)file.Value;if(blockers.Contains(target))blockers.Stop(target);else{if(!Confirm("本次运行按程序、标题和窗口类拦截此窗口？\n"+target))return;blockers.Enable(target);}ScanMany(new[]{9});return;}if(page==8){UninstallRows(new List<Finding>{file});return;}if(page==10){bool? enabled=SwitchState(file);if(enabled.HasValue)ToggleStartupRow(file,!enabled.Value);else ShowStartupFacts(file);return;}if(page==4)PreviewSoftware(new List<Finding>{file});else if(page==5)PreviewCompression(new List<Finding>{file});else v.Detail.Text=page==2||page==7?file.Detail:file.Path+Environment.NewLine+file.Detail;
 }
 void PreviewCompression(List<Finding> rows){
  if(rows.Count==0)return;
  Run(ct=>{var files=new List<Finding>();foreach(var row in rows){ct.ThrowIfCancellationRequested();var group=row.Value as CompressionGroup;
    if(group==null){if(row.Plan!=null&&row.Plan.Kind=="压缩")files.Add(row);continue;}
    foreach(var info in CompressionFiles(group,ct))files.Add(FileRow(new Entry{Path=info.FullName,Size=info.Length,Stamp=info.LastWriteTimeUtc.Ticks},"压缩","更改 NTFS 文件属性"));}
   var plans=UniqueFiles(files).Select(f=>f.Plan).ToList();UI(()=>{if(plans.Count==0){pages[5].Detail.Text="此范围当前没有符合条件的文件。";return;}
    string heading=String.Join("、",rows.Select(f=>f.Name));ReviewPanel(5,plans.Select(p=>p.Source+"　"+Core.Bytes(p.Size)),heading+" · "+plans.Count+" 个文件",()=>{if(!Confirm("仅压缩本次预览的 "+plans.Count+" 个文件？"))return false;RunFiles(5,plans);return true;});});},true);
 }
}
}
