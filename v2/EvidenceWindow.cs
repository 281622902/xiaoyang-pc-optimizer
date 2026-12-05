using System;using System.Drawing;using System.Windows.Forms;using System.Diagnostics;using System.Threading.Tasks;namespace DiskKeeper {partial class Desktop {void ShowEvidence(string path){string local=Evidence.Local(path);
  using(var f=new Form{Text="文件归属",Size=new Size(760,540),StartPosition=FormStartPosition.CenterParent}){var box=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,Text=local};box.LinkClicked+=(s,a)=>{Uri u;if(Uri.TryCreate(a.LinkText,UriKind.Absolute,out u)&&u.Scheme=="https")Process.Start(u.AbsoluteUri);};f.Controls.Add(box);
  var top=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true};f.Controls.Add(top);var terms=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=270};terms.Items.AddRange(Evidence.Terms);terms.SelectedIndex=0;top.Controls.Add(terms);var b=new RoundedButton{Text="联网查询",AutoSize=true};top.Controls.Add(b);
  b.Click+=async(o,a)=>{string t=terms.Text;if(!Confirm("将向 Microsoft Learn 发送公开查询词「"+t+"」。继续？"))return;b.Enabled=false;string result;try{result=await Task.Run(()=>Evidence.Online(t));}catch(Exception ex){result="联网查询不可用："+ex.Message;}if(!f.IsDisposed){box.Text=local+"\n"+result;b.Enabled=true;}};f.ShowDialog(this);}
 }
}}
