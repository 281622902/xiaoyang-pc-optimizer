using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
namespace DiskKeeper {
partial class Desktop {
 void LargeFiles(){string source=Pick("选择大文件来源目录（仅预览 100 MiB 及以上文件）");if(source==null)return;string dest=Pick("选择大文件迁移目标");if(dest==null)return;
  if(Protected(dest)||Core.Under(source,dest))throw new IOException("请选择独立的个人目标目录");
  Work(ct=>{Core.Safe(source);Core.Safe(dest);var files=Core.Files(Core.Scan(source,ct,x=>progress=x,dest)).Where(e=>e.Size>=100L*1024*1024&&!Protected(e.Path));var rows=Core.Archive(files,dest,false);UI(()=>ShowPlans(rows));});}
 void Shader(){string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"D3DSCache");if(!Directory.Exists(folder)){MessageBox.Show("本机未找到 DirectX 着色器缓存目录");return;}
  Work(ct=>{Core.Safe(folder);var rows=Core.Files(Core.Scan(folder,ct,x=>progress=x)).Where(e=>e.Stamp<DateTime.UtcNow.AddDays(-7).Ticks).Select(e=>new Plan{Kind="着色器缓存",Source=e.Path,Size=e.Size,Stamp=e.Stamp,Other="送回收站。下次运行图形应用时可能重新编译，首次加载较慢。"}).ToList();UI(()=>ShowPlans(rows));});}
 void AppCompression(){var a=apps.SelectedItem as Installed;if(a==null||!Directory.Exists(a.Location)){MessageBox.Show("请先读取软件清单，选择具有已登记安装目录的软件");return;}
  if(Core.Under(a.Location,Environment.GetFolderPath(Environment.SpecialFolder.Windows))||Path.GetDirectoryName(a.Location.TrimEnd('\\'))==null)throw new IOException("跳过系统或卷根目录");
  Work(ct=>{Core.Safe(a.Location);var rows=Core.Files(Core.Scan(a.Location,ct,x=>progress=x)).Select(e=>new Plan{Kind="压缩",Source=e.Path,Size=e.Size,Stamp=e.Stamp,Other="逐文件 NTFS 压缩，可通过文件属性撤销"}).ToList();UI(()=>ShowPlans(rows));});}
}
}
