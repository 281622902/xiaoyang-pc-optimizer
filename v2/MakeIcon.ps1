$ErrorActionPreference='Stop'
Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'BrandArt.cs'))) -ReferencedAssemblies System.Drawing
$sizes=16,24,32,48,64,128,256
$images=foreach($size in $sizes){
 $bitmap=[DiskKeeper.BrandArt]::Draw($size)
 $stream=[IO.MemoryStream]::new()
 try{$bitmap.Save($stream,[Drawing.Imaging.ImageFormat]::Png); ,$stream.ToArray()}finally{$bitmap.Dispose();$stream.Dispose()}
}
$writer=[IO.BinaryWriter]::new([IO.File]::Create((Join-Path $PSScriptRoot 'Brand.ico')))
try{
 $writer.Write([uint16]0);$writer.Write([uint16]1);$writer.Write([uint16]$sizes.Count)
 $offset=6+16*$sizes.Count
 for($i=0;$i -lt $sizes.Count;$i++){
  $dim=[byte]($sizes[$i]%256);$writer.Write($dim);$writer.Write($dim);$writer.Write([uint16]0)
  $writer.Write([uint16]1);$writer.Write([uint16]32);$writer.Write([uint32]$images[$i].Length);$writer.Write([uint32]$offset)
  $offset+=$images[$i].Length
 }
 foreach($data in $images){$writer.Write([byte[]]$data)}
}finally{$writer.Dispose()}

