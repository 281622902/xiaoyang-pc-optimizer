using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 string chatFilter="微信";List<Installed> appInventory;
 readonly Label[] badges=new Label[12];readonly ToolTip tips=new ToolTip();
 IEnumerable<Installed> AppsForScan(){if(!batchActive)return Installed.Read();return appInventory??(appInventory=Installed.Read().ToList());}
 void SyncStatus(int page){
  if(page==11||page==0||snapshots.Count==0)return;
  var parts=snapshots.Where(pair=>Module(pair.Key)==page).Select(x=>x.Value).ToList();
  if(parts.Count==0)return;var v=pages[page];if(page==2){Render(v);HomeResult chat;if(snapshots.TryGetValue(ChatId,out chat))v.Detail.Text=chat.Note??chat.Text;return;}
  string states=String.Join(" / ",parts.Select(r=>r.State).Distinct());
  if(!parts.Any(r=>r.State=="扫描完成"||r.State=="部分可读"||r.State=="处理后")){v.Summary.Text=states;v.Detail.Text=String.Join("  ",parts.Select(r=>r.Note??r.Text));return;}
  if(page==1){RefreshMarks();return;}
  v.Summary.Text=states+" · "+v.ResultCaption;if(page==6)v.Detail.Text="本轮扫描范围："+actualDuplicateScope;
 }
 List<Finding> ReadRoundHistory(System.Threading.CancellationToken ct){var log=new List<string>();if(File.Exists(HistoryFile)){var last=new Queue<string>();foreach(var line in File.ReadLines(HistoryFile)){ct.ThrowIfCancellationRequested();if(last.Count==2000)last.Dequeue();last.Enqueue(line);}log.AddRange(last.Reverse());}
  UI(()=>{log.InsertRange(0,history.Items.Cast<string>());});return log.Distinct().Select(x=>new Finding{Name=x,Category="操作记录",Path="",Detail=x}).ToList();}
 void ReloadHistory(){
  Run(ct=>{var records=ReadRoundHistory(ct);UI(()=>{DisplayHistory(records);
   var r=new HomeResult{Rows=records,State="扫描完成",Note="本机已有操作记录"};r.Text=CardText(11,records);
   snapshots[11]=r;finished[11]=DateTime.Now;notes[11].Text=r.Text;UpdateBadges();});},true);
 }
 void DisplayHistory(List<Finding> rows){history.BeginUpdate();try{history.Items.Clear();history.HorizontalExtent=0;history.Items.AddRange(rows.Select(r=>(object)r.Name).ToArray());foreach(var row in rows)MeasureHistory(row.Name);}finally{history.EndUpdate();}}
 string BadgeValue(int page,List<HomeResult> parts){
  var complete=parts.Where(r=>r.State=="扫描完成"||r.State=="部分可读"||r.State=="处理后").ToList();
  if(complete.Count==0)return String.Join("/",parts.Select(r=>r.State).Distinct());
  var rows=complete.SelectMany(r=>r.Rows).ToList();long size=rows.Where(r=>r.Size>=0).Sum(r=>r.Size);
  switch(page){case 7:return PrivacyCount(rows)+" 条已读";case 1:return Core.Bytes(DiscoveredSize());case 2: return Core.Bytes(UniqueFiles(rows).Sum(f=>f.Size));
   case 3:return Core.Bytes(rows.Where(f=>f.SourceChecked).Sum(f=>f.Size))+" 候选";case 4:int known=rows.Count(r=>r.Category==PortableKind);return known>0?known+" 款已核":rows.Count+" 款待核";case 5:return rows.Count+" 项候选";
   case 8:return rows.Count+" 款";case 9:int hits=rows.Count(r=>r.Category=="QQ 窗口候选");return hits>0?"识别 "+hits+" 项":"手选 "+rows.Count(r=>r.Category=="可指定窗口")+" 项";case 11:return rows.Count+" 条";default:return rows.Count+" 项";}
 }
 void UpdateBadges(){
  for(int i=1;i<badges.Length;i++){var b=badges[i];if(b==null)continue;var parts=snapshots.Where(x=>Module(x.Key)==i).Select(x=>x.Value).ToList();
   b.Visible=parts.Any(r=>(r.State=="扫描完成"||r.State=="处理后"||r.State=="部分可读")&&(r.Rows.Count>0||(i==1&&DiscoveredSize()>0)));if(parts.Count==0)continue;b.Text=BadgeValue(i,parts);
   tips.SetToolTip(b,String.Join("\n",parts.Select(r=>r.State+" · "+r.Text)));}}
 Control NavRow(int page,Button b){
  var row=new Panel{Width=174,Height=43,Margin=new Padding(0,0,0,1),Padding=Padding.Empty,BackColor=Color.FromArgb(246,250,249)};
  b.Text=Titles[page];b.Dock=DockStyle.Fill;b.TextAlign=ContentAlignment.MiddleLeft;b.Margin=Padding.Empty;b.Padding=new Padding(49,0,0,0);b.Paint+=(sender,e)=>{float d=IconPixels(NavInk);PaintMenuGlyph(e.Graphics,page,b.Font.Height*1.35f,(b.ClientSize.Height-d)/2f,d,active==page);};row.Controls.Add(b);
  var badge=new BadgeLabel{Visible=false,BackColor=Color.FromArgb(211,57,68),ForeColor=Color.White,Cursor=Cursors.Hand,Font=new Font("Microsoft YaHei UI",7.5f,FontStyle.Bold)};
  badge.Click+=(s,e)=>{if(job==null)Go(page);};row.Controls.Add(badge);badges[page]=badge;badge.TextChanged+=(s,e)=>badge.Place();badge.FontChanged+=(s,e)=>badge.Place();row.Resize+=(s,e)=>badge.Place();badge.Place();return row;
 }
 void AfterProcessed(int page,HashSet<string> done){
  if(done.Count==0)return;foreach(int id in snapshots.Keys.ToList()){
   if(!finished.ContainsKey(id))continue;var r=snapshots[id];if(!Recyclable(id)&&Module(id)!=page&&id!=3&&id!=6)continue;
   if(id==5){if(page==5){r.State="处理后";r.Text=CardText(5,r.Rows);notes[id].Text=r.Text;}continue;}
   var remaining=r.Rows.Where(f=>!done.Contains(f.Path)).ToList();if(remaining.Count==r.Rows.Count&&Module(id)!=page)continue;
   r.Rows=remaining;r.State="处理后";r.Text=CardText(id,remaining);notes[id].Text="剩余 · "+r.Text;
   if(id!=11&&Module(id)!=page){var v=pages[Module(id)];if(v.Rows.RemoveAll(f=>done.Contains(f.Path))>0)Render(v);}
  }UpdateOverview("本轮结果已更新");
 }
}
}





