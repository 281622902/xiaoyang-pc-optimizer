$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$old=Join-Path $PSScriptRoot 'release-v2.3.2/逐页实测'
$new=Join-Path $PSScriptRoot 'release-v2.3.3/逐页实测'
function Compare-Frame($label,$name){
 $a=[Drawing.Bitmap]::new((Join-Path $old ($name+'.png')))
 $b=[Drawing.Bitmap]::new((Join-Path $new ($name+'.png')))
 try{
  if($a.Size -ne $b.Size){throw "窗口尺寸不一致：$name"}
  $out=[Drawing.Bitmap]::new($a.Width*2,$a.Height)
  $g=[Drawing.Graphics]::FromImage($out)
  try{$g.DrawImageUnscaled($a,0,0);$g.DrawImageUnscaled($b,$a.Width,0);$out.Save((Join-Path $new ("改前改后-"+$label+".png")),[Drawing.Imaging.ImageFormat]::Png)}finally{$g.Dispose();$out.Dispose()}
 }finally{$a.Dispose();$b.Dispose()}
}
function Bounds($dir,$name,$x,$y,$w,$h,$mode){
 $b=[Drawing.Bitmap]::new((Join-Path $dir ($name+'.png')))
 try{
  $left=$x+$w;$right=-1;$top=$y+$h;$bottom=-1
  for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){
   $c=$b.GetPixel($i,$j)
   $hit=if($mode -eq 'red'){$c.R -gt 140 -and $c.R-$c.G -gt 65 -and $c.R-$c.B -gt 52}else{[Math]::Min([int]$c.R,[Math]::Min([int]$c.G,[int]$c.B)) -lt 185}
   if($hit){$left=[Math]::Min($left,$i);$right=[Math]::Max($right,$i);$top=[Math]::Min($top,$j);$bottom=[Math]::Max($bottom,$j)}
  }}
  if($right -lt 0){throw "未找到图形 $name"}
  "{0}×{1}" -f ($right-$left+1),($bottom-$top+1)
 }finally{$b.Dispose()}
}
Compare-Frame '首页' '首页-1000'
Compare-Frame 'C盘' '02-C盘来源与图标'
Compare-Frame '软件搬家' '软件搬家-同机图标'
Compare-Frame '启动项' '启动-全部'
Compare-Frame '窄窗' '首页-780'
Compare-Frame '放大布局' '首页-放大布局'
$items=@(
 @('首页导航','首页-1000',35,140,25,30,'ink'),
 @('搬家导航','首页-1000',35,275,25,25,'ink'),
 @('C盘网易云音乐','02-C盘来源与图标',280,286,42,40,'red'),
 @('Motrix 列表','软件搬家-同机图标',257,224,35,40,'ink'),
 @('Ollama 启动列表后备图标','启动-全部',224,260,36,40,'ink'),
 @('Snipaste 启动列表','启动-全部',224,326,36,40,'ink')
)
$lines=foreach($spec in $items){
 $coords=$spec[1..6]
 $before=Bounds $old @coords
 $after=Bounds $new @coords
 $spec[0]+": "+$before+" → "+$after
}
$lines | Set-Content -LiteralPath (Join-Path $new '图标改前改后实测.txt') -Encoding UTF8
$lines