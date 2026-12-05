using System;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
partial class PageProbe {
 delegate bool EnumAudit(IntPtr handle,IntPtr data);
 [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint id,EnumAudit cb,IntPtr data);
 [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
 static ContextMenuStrip AuditMenu(int page,string item=null){
  Btn("更多").PerformClick();Pump(70);ContextMenuStrip menu=null;
  EnumThreadWindows(GetCurrentThreadId(),delegate(IntPtr h,IntPtr d){var c=Control.FromHandle(h) as ContextMenuStrip;if(c!=null&&c.Visible)menu=c;return true;},IntPtr.Zero);
  Check(menu!=null,"more menu opens "+page);
  Console.WriteLine("MENU "+page+" "+String.Join(" / ",menu.Items.Cast<ToolStripItem>().Select(x=>x.Text)));
  if(item!=null){var action=menu.Items.Cast<ToolStripItem>().First(i=>i.Text.StartsWith(item));menu.Close();action.PerformClick();}else menu.Close();
  return menu;
 }
 static void Audit239(){
  for(int p=0;p<12;p++){Go(p);if(new[]{1,3,4,5,6}.Contains(p))AuditMenu(p);
   if(p==0){var cards=(System.Collections.IDictionary)F(form,"cards");foreach(System.Collections.DictionaryEntry e in cards){var chk=(CheckBox)e.Value;var before=chk.Checked;chk.AccessibilityObject.DoDefaultAction();Check(chk.Checked!=before,"toggle "+chk.Text);chk.AccessibilityObject.DoDefaultAction();Check(chk.Checked==before,"restore "+chk.Text);}}
   if(p==8){Link239();var grid=GridFor(8);foreach(bool asc in new[]{true,false}){var args=new DataGridViewCellMouseEventArgs(5,-1,0,0,new MouseEventArgs(MouseButtons.Left,1,1,1,0));typeof(DataGridView).GetMethod("OnColumnHeaderMouseClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(grid,new object[]{args});
    var data=grid.Rows.Cast<DataGridViewRow>().Select(r=>""+r.Cells[5].Value).ToArray();var known=data.Where(d=>d!="未知").ToArray();var expected=(asc?known.OrderBy(d=>d):known.OrderByDescending(d=>d)).Concat(data.Where(d=>d=="未知"));Check(known.Length>0&&data.SequenceEqual(expected),"installation date order, unknown last "+asc);}}
   if(p==10){Btn("重新扫描").PerformClick();Idle();foreach(var button in ((System.Collections.Generic.List<Button>)F(form,"startupTabs")).Where(b=>b.Visible)){button.PerformClick();Pump(60);Console.WriteLine("FILTER "+button.Text+" "+GridFor(10).Rows.Count);Check(button.ForeColor==System.Drawing.Color.White,"selected tab "+button.Text);}}
  }
 }
}
