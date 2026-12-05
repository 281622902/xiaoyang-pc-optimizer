param([string]$ReleaseFolder='release-v2.3.1')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$d=Join-Path (Join-Path $PSScriptRoot $ReleaseFolder) '逐页实测'
function Get-FramePath($name){
 $folder=if($name.StartsWith('参考-')){Join-Path $PSScriptRoot 'release-v2.3.1/逐页实测'}else{$d}
 Join-Path $folder ($name+'.png')
}
function Measure-Ink($file,$x,$y,$width,$height,$mode='ink'){
  $im=[Drawing.Bitmap]::new((Get-FramePath $file))
  try{
    $l=$x+$width;$r=-1;$t=$y+$height;$b=-1
    for($j=$y;$j -lt ($y+$height);$j++){for($i=$x;$i -lt ($x+$width);$i++){
      $c=$im.GetPixel($i,$j)
      $match=switch($mode){red {$c.R -gt 140 -and $c.R-$c.G -gt 65 -and $c.R-$c.B -gt 52} green {$c.G -gt $c.R+35 -and $c.G -gt $c.B+10} default {[Math]::Min([Math]::Min([int]$c.R,[int]$c.G),[int]$c.B) -lt 185}}
      if($match){$l=[Math]::Min($l,$i);$r=[Math]::Max($r,$i);$t=[Math]::Min($t,$j);$b=[Math]::Max($b,$j)}
    }}
    if($r -lt 0){throw "无图形 $file ($x,$y)"}
    [pscustomobject]@{left=$l;top=$t;right=$r;bottom=$b;width=$r-$l+1;height=$b-$t+1}
  }finally{$im.Dispose()}
}
function Join-Frames($ref,$own,$name){
  $a=[Drawing.Bitmap]::new((Get-FramePath $ref));$b=[Drawing.Bitmap]::new((Get-FramePath $own))
  try{$bm=[Drawing.Bitmap]::new($a.Width+$b.Width,[Math]::Max($a.Height,$b.Height));$g=[Drawing.Graphics]::FromImage($bm);try{$g.Clear([Drawing.Color]::White);$g.DrawImageUnscaled($a,0,0);$g.DrawImageUnscaled($b,$a.Width,0);$bm.Save((Join-Path $d ($name+'.png')),[Drawing.Imaging.ImageFormat]::Png)}finally{$g.Dispose();$bm.Dispose()}}finally{$a.Dispose();$b.Dispose()}
}
$spec=@(
@('导航大文件图标','参考-C盘',34,275,23,25,'02-C盘来源与图标',35,275,26,25,'ink'),
@('网易云音乐来源图标','参考-C盘',286,361,37,40,'02-C盘来源与图标',280,286,39,39,'red'),
@('Motrix 软件图标','参考-软件搬家',273,229,34,39,'软件搬家-同机图标',258,224,34,39,'ink'),
@('Motrix 名称起点','参考-软件搬家',312,231,165,18,'软件搬家-同机图标',293,226,168,18,'ink'),
@('Motrix 左选框','参考-软件搬家',244,234,23,29,'软件搬家-同机图标',230,228,23,30,'ink'),
@('软件行末按钮','参考-软件搬家',833,229,104,40,'软件搬家-目标与选择',869,224,99,42,'green'),
@('C 盘左栏红色徽标','参考-C盘',115,172,61,23,'02-C盘来源与图标',124,172,64,25,'red')
)
foreach($pair in $spec){
 $a=Measure-Ink $pair[1] $pair[2] $pair[3] $pair[4] $pair[5] $pair[11]
 $b=Measure-Ink $pair[6] $pair[7] $pair[8] $pair[9] $pair[10] $pair[11]
 '{0}　参考 {1}×{2} @({3},{4})　小杨 {5}×{6} @({7},{8})' -f $pair[0],$a.width,$a.height,$a.left,$a.top,$b.width,$b.height,$b.left,$b.top
}
Join-Frames '参考-C盘' '02-C盘来源与图标' '同尺度-C盘来源'
Join-Frames '参考-软件搬家' '软件搬家-同机图标' '同尺度-软件搬家'
Join-Frames '参考-软件压缩' '软件压缩-单行与批量' '同尺度-软件压缩'
