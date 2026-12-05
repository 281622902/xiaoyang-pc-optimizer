$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
[void](New-Item -ItemType Directory -Force -Path release)
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /codepage:65001 /optimize+ /platform:anycpu /target:winexe '/out:release\小杨电脑优化.exe' /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll Core.cs Desktop.cs Evidence.cs Recycle.cs Monitor.cs GraphicsMemory.cs MemoryTool.cs Home.cs AppMove.cs FileStreams.cs PopupRules.cs Extras.cs CombinedScan.cs
if($LASTEXITCODE){throw "Build failed ($LASTEXITCODE)"}











