using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
partial class PageProbe {
 static partial void More(string stage){if(stage=="clean")Clean();else Other(stage);}
 static partial void Other(string stage);
 static void Only(params int[] chosen){foreach(DictionaryEntry p in (IDictionary)F(form,"cards"))((CheckBox)p.Value).Checked=chosen.Contains((int)p.Key);}
 static void Clean(){Only(1);Set(Page(1),"Scope",@"C:\");Btn("一键扫描").PerformClick();Idle();Btn("立即处理").PerformClick();Pump(120);
  Check((int)F(form,"active")==1,"C selected");var icons=(HashSet<string>)F(form,"realIcons");Console.WriteLine("PRODUCT ICONS "+String.Join(" / ",icons.Where(n=>new[]{"QQ","网易云音乐","百度网盘","Google Chrome","Microsoft Edge"}.Contains(n))));
  var chrome=All(form).OfType<CheckBox>().First(c=>c.Visible&&c.AccessibleName=="Google Chrome 勾选");var parent=chrome.Parent;
  var badge=parent.Controls.Cast<Control>().Single(x=>x.AccessibleName=="Google Chrome 可清理容量");Check(badge.BackColor.R>badge.BackColor.G&&badge.ForeColor==Color.White,"eligible bytes have red badge");Hover(chrome);Save("02-C盘来源与图标");bool initial=chrome.Checked;chrome.AccessibilityObject.DoDefaultAction();Pump(100);
  chrome=All(form).OfType<CheckBox>().First(c=>c.Visible&&c.AccessibleName=="Google Chrome 勾选");Check(chrome.Checked!=initial,"visible checkbox toggled");Hover((Control)F(form,"status"));Save("02-C盘撤选");Check(icons.Contains("Google Chrome")&&icons.Contains("Microsoft Edge"),"registered program icons extracted");Check(All(form).OfType<CheckBox>().Any(c=>!c.Enabled&&c.AccessibleName==".NET 原生程序集映像 勾选"),"protected item stays disabled");
 }
}