using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop {
 readonly Dictionary<string,string> chatFolders=new Dictionary<string,string>();
 Button wechatTab,qqTab,chatBottomPreview;
 Label chatPicked;CheckBox chatRecycle;
 Control ChatFooter(WorkspacePage v){var box=Grid(2,2);box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));box.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));box.RowStyles.Add(new RowStyle(SizeType.Percent,100));box.RowStyles.Add(new RowStyle(SizeType.AutoSize));box.Controls.Add(v.Detail,0,0);box.SetColumnSpan(v.Detail,2);chatPicked=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};var selections=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};chatRecycle=new CheckBox{Text="清理到回收站",AutoSize=true,Checked=true};chatRecycle.CheckedChanged+=(s,e)=>ChatSummary(v);selections.Controls.Add(chatRecycle);selections.Controls.Add(chatPicked);box.Controls.Add(selections,0,1);chatBottomPreview=Act("预览勾选项",()=>Prepare(2),true);chatBottomPreview.Enabled=false;box.Controls.Add(chatBottomPreview,1,1);return box;}

 ComboBox chatKind,chatAge,chatAccount;
 readonly Dictionary<string,string> lastAccount=new Dictionary<string,string>();
 readonly Dictionary<string,int[]> chatOptions=new Dictionary<string,int[]>();
 bool changingChat;
 int ChatId {get{return chatFilter=="QQ"?22:21;}}
 string ChatScope(int id){return pages[2].Scope;}

 void ChatTools(WorkspacePage page){
  wechatTab=Act("微信专清",()=>SelectChat("微信"));qqTab=Act("QQ 专清",()=>SelectChat("QQ"));
  var selectors=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Fill,BackColor=Light,Padding=new Padding(3),Margin=Padding.Empty};
  ((TableLayoutPanel)page.Tools.Parent).Controls.Add(selectors,0,1);
  selectors.Controls.Add(wechatTab);selectors.Controls.Add(qqTab);
  var filters=page.Tools;chatAccount=ChatChoice(page,filters,"聊天账户",new[]{"尚无账户"});
  chatAge=ChatChoice(page,filters,"修改时间",new[]{"不限修改时间","近 7 天","近 30 天","90 天以前"});chatKind=ChatChoice(page,filters,"附件类型",new[]{"全部类型","图片","视频","音频","文档","压缩包","安装包","程序缓存","频道资源缓存","语音辅助文件","更新辅助文件"});

  SetTabColors();foreach(var b in page.Tools.Controls.OfType<Button>().Where(x=>x.Text=="预览勾选项"))b.Enabled=false;
 }
 ComboBox ChatChoice(WorkspacePage page,FlowLayoutPanel selectors,string label,string[] items){
  var box=new ComboBox{AccessibleName=label,DropDownStyle=ComboBoxStyle.DropDownList,Width=112,Margin=new Padding(3,6,3,1)};
  box.Items.AddRange(items);box.SelectedIndex=0;
  box.SelectedIndexChanged+=(s,e)=>{if(!changingChat){page.Offset=0;Render(page);}};
  selectors.Controls.Add(box);return box;
 }
 void SetTabColors(){
  foreach(var tab in new[]{wechatTab,qqTab}){bool chosen=(tab==qqTab)==(chatFilter=="QQ");tab.BackColor=chosen?Green:Light;tab.ForeColor=chosen?Color.White:Green;}
 }
 void SelectChat(string product){
  foreach(var review in pages[2].Panel.Controls.Cast<Control>().Where(c=>c.Name=="Review").ToList())review.Dispose();
  if(chatAccount.SelectedIndex>=0)lastAccount[chatFilter]=chatAccount.Text;
  chatOptions[chatFilter]=new[]{chatKind.SelectedIndex,chatAge.SelectedIndex};chatFilter=product;
  int[] options;if(!chatOptions.TryGetValue(product,out options))options=new[]{0,0};
  changingChat=true;try{chatKind.SelectedIndex=options[0];chatAge.SelectedIndex=options[1];}finally{changingChat=false;}
  pages[2].Offset=0;SetTabColors();Render(pages[2]);
  HomeResult r;pages[2].Detail.Text=snapshots.TryGetValue(ChatId,out r)?r.Note??r.Text:Hints[2];
 }
 IEnumerable<Finding> CurrentChat(IEnumerable<Finding> rows){
  var result=rows.Where(f=>f.Category.StartsWith(chatFilter+" · ",StringComparison.Ordinal));
  if(chatAccount.SelectedIndex>=0)result=result.Where(f=>f.Account==chatAccount.Text);
  if(chatKind.SelectedIndex>0)result=result.Where(f=>f.MediaType==chatKind.Text);
  int age=chatAge.SelectedIndex;
  if(age>0){long cutoff=DateTime.UtcNow.AddDays(age==1?-7:age==2?-30:-90).Ticks;result=result.Where(f=>f.File!=null&&(age==3?f.File.Stamp<cutoff:f.File.Stamp>=cutoff));}
  return result;
 }
 IEnumerable<Finding> ChatMatches(WorkspacePage v){
  var rows=CurrentChat(v.Rows);string q=v.Search.Text.Trim();
  if(q.Length!=0)rows=rows.Where(f=>(f.Name+" "+f.Category+" "+f.Path).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
  return rows;
 }
 void SyncChatAccounts(WorkspacePage v){
  var available=v.Rows.Where(f=>f.Category.StartsWith(chatFilter+" · ")).Select(f=>f.Account).Distinct().ToArray();if(available.Length==0)available=new[]{"尚无账户"};
  string old;bool switched=(chatAccount.Tag as string)!=chatFilter;
  if(!switched&&chatAccount.Items.Cast<string>().SequenceEqual(available))return;
  if(!switched)old=chatAccount.Text;else lastAccount.TryGetValue(chatFilter,out old);
  changingChat=true;try{chatAccount.Items.Clear();chatAccount.Items.AddRange(available);chatAccount.SelectedIndex=Math.Max(0,Array.IndexOf(available,old));chatAccount.Tag=chatFilter;}finally{changingChat=false;}
 }
 void ChatSummary(WorkspacePage page){
  var matches=ChatMatches(page).ToList();var marked=matches.Where(f=>f.Marked&&f.Plan!=null).ToList();
  HomeResult result;string state=snapshots.TryGetValue(ChatId,out result)?result.State:"尚未扫描";
  page.Summary.Text=chatFilter+" · "+state+"　·　匹配 "+matches.Count+" 项　·　已选 "+marked.Count+" 项 / "+Core.Bytes(marked.Sum(f=>f.Size));
  if(chatBottomPreview!=null){chatBottomPreview.Enabled=marked.Count>0;chatPicked.Text="已选 "+marked.Count+" 项 · "+Core.Bytes(marked.Sum(f=>f.Size))+(chatRecycle.Checked?"":"　永久删除");}
 }
 void RefreshChats(){
  SaveFileMarks();scanElapsed.Restart();currentModule="正在发现微信和 QQ 数据目录";ShowScanningPage(ChatId,0,2);
  Run(ct=>{try{foreach(int id in new[]{21,22}){ct.ThrowIfCancellationRequested();unreadable=0;var found=new List<Finding>();string note=null;try{found=ScanChat(id,ct);}catch(System.UnauthorizedAccessException){note="当前账户无权读取数据目录";}catch(System.IO.IOException ex){note=ex.Message;}
    ct.ThrowIfCancellationRequested();string state=note!=null?"不可用":unreadable>0?"部分可读":"扫描完成";UI(()=>{ct.ThrowIfCancellationRequested();string prefix=id==21?"微信 · ":"QQ · ";ApplyFileMarks(2,found);Results(2,pages[2].Rows.Where(f=>!f.Category.StartsWith(prefix)).Concat(found).ToList());var r=new HomeResult{Rows=found,State=state,Note=note??Hints[2],Text=CardText(id,found)};snapshots[id]=r;notes[id].Text=r.Text;finished[id]=DateTime.Now;UpdateBadges();if(id==ChatId)pages[2].Detail.Text=r.Note;});}
   }finally{UI(()=>{ring.StopSpin();scanPanel.Hide();scanElapsed.Stop();currentModule=null;SyncStatus(2);});}},true);
 }
 void ChooseChatFolder(){
  string p=Pick("选择"+chatFilter+"数据目录");if(p==null)return;
  if(System.IO.Path.GetFullPath(p).TrimEnd((char)92)==System.IO.Path.GetPathRoot(p).TrimEnd((char)92))throw new System.IO.IOException("请选择聊天数据目录或账户目录");
  chatFolders[chatFilter]=p;pages[2].Summary.Text=chatFilter+"目录已选，点击重新扫描后更新。";
 }
}
}