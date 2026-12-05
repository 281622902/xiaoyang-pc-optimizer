using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 readonly ImageList rowIcons=new ImageList{ImageSize=new Size(19,19),ColorDepth=ColorDepth.Depth32Bit};
 Bitmap PageGlyph(int page){var bmp=new Bitmap(32,32);using(var g=Graphics.FromImage(bmp))PaintMenuGlyph(g,page,3,3,26,true);return bmp;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ShellFileInfo{public IntPtr icon;public int index;public uint attributes;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string display;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,uint attributes,out ShellFileInfo info,uint length,uint flags);
 static Bitmap ExtensionIcon(string ext){ShellFileInfo info;
  SHGetFileInfo("item"+ext,128,out info,(uint)Marshal.SizeOf(typeof(ShellFileInfo)),0x100|0x10);if(info.icon==IntPtr.Zero)return null;
  try{using(var ic=Icon.FromHandle(info.icon))return ic.ToBitmap();}finally{DestroyIcon(info.icon);}
 }
 void BindRows(int page,WorkspacePage v){
  if(page<2||page>10)return;v.List.SmallImageList=rowIcons;
  ListViewItem hovered=null;
  Action<ListViewItem> track=next=>{if(hovered==next)return;if(hovered!=null&&hovered.ListView!=null)hovered.BackColor=Color.Empty;
   hovered=next;if(hovered!=null)hovered.BackColor=Light;};
  v.List.MouseMove+=(s,e)=>track(v.List.GetItemAt(e.X,e.Y));v.List.MouseLeave+=(s,e)=>track(null);
 }
 void RowIcon(int page,Finding row,ListViewItem item){
  if(page<2||page>10)return;string ext=row.File!=null||row.Plan!=null?Path.GetExtension(row.Path):null;
  string product=row.Value is Installed?row.Name:null;string key=product!=null?"app:"+product:!String.IsNullOrEmpty(ext)?"ext:"+ext:"page:"+page;
  if(!rowIcons.Images.ContainsKey(key)){
   Bitmap icon=product!=null?InstalledIcon(product):!String.IsNullOrEmpty(ext)?ExtensionIcon(ext):null;
   rowIcons.Images.Add(key,icon??PageGlyph(page));
  }
  item.ImageKey=key;if(page==3){item.UseItemStyleForSubItems=false;item.SubItems[2].ForeColor=Color.FromArgb(185,43,56);}
 }
}
}