using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 readonly Dictionary<string,bool> overrides=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
 bool renderingClean,queuedMarks;
 static string ChoiceKey(Finding f){return f.Path+"\n"+f.Identity+"\n"+f.Plan.Kind+"\n"+f.Plan.Size+"\n"+f.Plan.Stamp;}
 void RememberChoice(Finding f){if(f.Plan==null)return;string key=ChoiceKey(f);
  if(f.Marked==f.Recommended)overrides.Remove(key);else overrides[key]=f.Marked;
  if(!queuedMarks&&IsHandleCreated){queuedMarks=true;BeginInvoke((Action)(()=>{queuedMarks=false;RefreshMarks();DrawTiles();}));}
 }
 void RestoreChoices(List<Finding> rows){var alive=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var f in rows){string key=ChoiceKey(f);alive.Add(key);bool choice;if(overrides.TryGetValue(key,out choice))f.Marked=choice;}
  foreach(var old in overrides.Keys.Where(k=>!alive.Contains(k)).ToList())overrides.Remove(old);
 }
 void MarkGroup(){var rows=section==null?pages[1].Rows:section.Files;if(rows.Count==0)return;bool set=rows.Any(f=>!f.Marked);foreach(var f in rows){f.Marked=set;RememberChoice(f);}Render(pages[1]);RefreshMarks();}
 void RefreshMarks(){if(cleanTree==null||!cleanScanned||buildingTree)return;var v=pages[1];var chosen=v.Rows.Where(f=>f.Marked).ToList();var inv=inventory;
  foreach(TreeNode node in cleanTree.Nodes){UpdateMark(node);foreach(TreeNode child in node.Nodes)UpdateMark(child);}
  v.Summary.Text="扫描发现 "+Core.Bytes(DiscoveredSize())+"   ·   可处理 "+Total(v.Rows)+"   ·   已选可清理 "+Total(chosen);
  if(cleanPreview!=null)cleanPreview.Enabled=chosen.Count>0;if(finished.ContainsKey(1)){var r=snapshots[1];r.Text=CardText(1,r.Rows);notes[1].Text=r.Text;UpdateBadges();}
  if(cleanDiskLabel!=null&&inv!=null)cleanDiskLabel.Text="所在卷实占 "+Core.Bytes(inv.VolumeUsed)+"   ·   已归类逻辑量 "+Core.Bytes(inv.Bytes)+"   ·   可清理 "+Core.Bytes(v.Rows.Sum(f=>f.Size))+"   ·   未读 "+inv.Misses+" 处";
 }
 void UpdateMark(TreeNode n){var sec=n.Tag as CleanSection;var list=sec==null?pages[1].Rows:sec.Files;if(list.Count==0)return;int count=list.Count(f=>f.Marked);string original=n.Text;int at=original.IndexOf(" 〔");if(at>=0)original=original.Substring(0,at);n.Text=original+" 〔"+(count==0?"未选":count==list.Count?"全选":"部分")+" "+count+"/"+list.Count+"〕";}
 Label cleanDiskLabel;
}
}

