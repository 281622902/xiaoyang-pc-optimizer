using System;
using System.Drawing;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop {
 sealed class ActivityRing:Control {
  readonly Timer animation=new Timer{Interval=75};int angle;
  public ActivityRing(){DoubleBuffered=true;animation.Tick+=(s,e)=>{angle=(angle+18)%360;Invalidate();if(Advance!=null)Advance();};}
  public Action Advance;public bool Running{get{return animation.Enabled;}}public int Angle{get{return angle;}}public void StartSpin(){angle=0;animation.Start();Invalidate();}
  public void StopSpin(){animation.Stop();Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   float d=Math.Min(30,Math.Min(Width-8,Height-8));if(d<=0)return;
   var r=new RectangleF((Width-d)/2,(Height-d)/2,d,d);
   using(var rail=new Pen(Color.FromArgb(202,236,223),4))e.Graphics.DrawEllipse(rail,r);
   if(animation.Enabled)using(var arc=new Pen(Green,4)){arc.StartCap=arc.EndCap=System.Drawing.Drawing2D.LineCap.Round;e.Graphics.DrawArc(arc,r,angle,245);}
  }
  protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
 }
 readonly ActivityRing ring=new ActivityRing{Dock=DockStyle.Left,Width=50};
 readonly Panel scanPanel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(22),BackColor=Color.White,Visible=false};
 readonly Label scanTitle=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Microsoft YaHei UI",18,FontStyle.Bold)};
 readonly Label scanMessage=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.DimGray,AutoEllipsis=true};
 readonly Label lastResult=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.DimGray,AutoEllipsis=true};
 readonly ProgressBar moduleProgress=new ProgressBar{Dock=DockStyle.Fill};
 readonly Control sourceRows=new BufferedScanSurface{Dock=DockStyle.Fill};
 sealed class BufferedScanSurface:Control{public BufferedScanSurface(){DoubleBuffered=true;}}
 sealed class LiveSource{public string Name,Metric;public bool Active;}
 volatile LiveSource[] liveSources;int currentId;Button scanCancel;string previousResult="";bool presentingScan;
 void BuildScanPanel(){
  var layout=Grid(1,6);layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
  foreach(int h in new[]{62,42,6,0,39,48})layout.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
  scanPanel.Controls.Add(layout);var heading=new Panel{Dock=DockStyle.Fill};heading.Controls.Add(scanTitle);heading.Controls.Add(ring);layout.Controls.Add(heading,0,0);
  layout.Controls.Add(scanMessage,0,1);layout.Controls.Add(moduleProgress,0,2);layout.Controls.Add(sourceRows,0,3);layout.Controls.Add(lastResult,0,4);
  scanCancel=Act("取消扫描",RequestCancel,true);scanCancel.Anchor=AnchorStyles.Right;layout.Controls.Add(scanCancel,0,5);
  sourceRows.Paint+=(s,e)=>PaintScanSources(e.Graphics);ring.Advance=()=>sourceRows.Invalidate();body.Controls.Add(scanPanel);
 }
 void PaintScanSources(Graphics g){
  var rows=liveSources;if(rows==null)return;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  int h=Math.Min(52,Math.Max(24,(sourceRows.Height-10)/Math.Max(1,rows.Length)));int y=8;
  using(var faint=new Pen(Color.FromArgb(232,239,236)))using(var arc=new Pen(Green,2)){
   foreach(var r in rows){
    int cy=y+h/2;if(r.Active&&ring.Running){g.DrawEllipse(faint,10,cy-7,14,14);g.DrawArc(arc,10,cy-7,14,14,ring.Angle,225);}
    else PaintMenuGlyph(g,currentId==21||currentId==22?2:currentId,10,cy-7,14,false);
    int w=sourceRows.Width;var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
    TextRenderer.DrawText(g,r.Name,Font,new Rectangle(38,y,w/2-38,h),Dark,flags);
    TextRenderer.DrawText(g,r.Metric,Font,new Rectangle(w/2,y,w/2-10,h),r.Active?Green:Color.DimGray,flags|TextFormatFlags.Right);
    g.DrawLine(faint,38,y+h-1,w-9,y+h-1);
    if(r.Active&&ring.Running&&w>90){int span=Math.Min(54,(w-48)/3);float x=38+(w-48-span)*ring.Angle/360f;g.DrawLine(arc,x,y+h-1,x+span,y+h-1);}
    y+=h;
   }
  }
 }
 void SetStage(string label,string metric){
  liveSources=new[]{new LiveSource{Name=label,Metric=metric,Active=true}};
 }
 void UpdateLiveVolume(Inventory data,string activeGroup){
  var families=new[]{"系统相关","应用程序","个人文件","缓存文件","临时文件","备份文件","其他或未知"};
  var rows=new LiveSource[families.Length];
  for(int i=0;i<rows.Length;i++){
   string group=families[i];long bytes=0,count=0;foreach(var b in data.Buckets.Values)if(b.Origin.Group==group){bytes+=b.Bytes;count+=b.Count;}
   rows[i]=new LiveSource{Name=group,Active=activeGroup==group,Metric=count>0?count.ToString("N0")+" 个 · "+Core.Bytes(bytes):"尚无读数"};
  }
  liveSources=rows;
 }
 void ShowScanningPage(int id,int index,int total){
  presentingScan=true;try{Go(Module(id));}finally{presentingScan=false;}
  currentId=id;scanTitle.Text=cards[id].Text;scanTitle.ForeColor=Green;
  SetStage(cards[id].Text,"检测中…");moduleProgress.Maximum=total;moduleProgress.Value=index;
  lastResult.Text=previousResult.Length==0?"":previousResult;
  scanCancel.Enabled=true;ring.StartSpin();scanPanel.Show();scanPanel.BringToFront();RefreshScanPanel();
 }
 void RefreshScanPanel(){scanMessage.Text=currentModule+"　·　"+scanElapsed.Elapsed.TotalSeconds.ToString("0.0")+" 秒　"+scanCount;}
 void CompleteStep(int index,string name,string result){
  previousResult=name+"　"+result.Replace("\n","　");moduleProgress.Value=index+1;lastResult.Text=previousResult;
 }
}
}
