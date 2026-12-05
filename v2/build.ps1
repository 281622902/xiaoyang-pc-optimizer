$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot)
[void](New-Item -ItemType Directory -Force -Path release-v2.3.11)
$sources=Get-ChildItem -LiteralPath v2 -Filter '*.cs' | ForEach-Object FullName
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /target:winexe '/out:release-v2.3.11\小杨电脑优化.exe' /resource:v2/ComputerDisc.png,ComputerDisc.png /win32icon:v2/Brand.ico /win32manifest:v2/app.manifest /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.ServiceProcess.dll /r:System.Management.dll Core.cs Monitor.cs MemoryTool.cs GraphicsMemory.cs FileStreams.cs Recycle.cs $sources
if($LASTEXITCODE){throw "编译失败 $LASTEXITCODE"}
