$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
Add-Type -Path (Join-Path $PSScriptRoot UiProbe.cs)
$exe=(Resolve-Path 'release-v2.1\小杨电脑优化.exe').Path
$p=Start-Process -FilePath $exe -PassThru
try {
 $sw=[Diagnostics.Stopwatch]::StartNew()
 do {Start-Sleep -Milliseconds 100;$wnd=[UiProbe]::Window($p.Id,'小杨电脑优化')} while ($wnd -eq [IntPtr]::Zero -and $sw.Elapsed.TotalSeconds -lt 20)
 [UiProbe]::Click($wnd,'一键扫描')
 do {Start-Sleep -Seconds 3;$labels=[UiProbe]::Labels($wnd);if($p.HasExited){throw '程序提前退出'}} while ($labels -notcontains '立即处理' -and $sw.Elapsed.TotalMinutes -lt 20)
 if($labels -notcontains '立即处理'){[UiProbe]::Click($wnd,'取消任务');throw '超时取消'}
 $labels | Where-Object {$_ -match '可清理|可选回收合计|条访问记录'}
 [UiProbe]::Click($wnd,'立即处理')
 Start-Sleep -Seconds 1
 [UiProbe]::Labels($wnd) | Where-Object {$_ -match '^所在卷实占|^可清理|不可用|拒绝|异常|访问|格式|无效|路径|不支持|非法|目录|参数|未将|字符|File|could'}
 $p.Refresh();"elapsedSeconds=$([int]$sw.Elapsed.TotalSeconds) peakMiB=$([math]::Round($p.PeakWorkingSet64/1MB,2))"
}finally{if(!$p.HasExited){[UiProbe]::PostMessage([UiProbe]::Window($p.Id,'小杨电脑优化'),16,[IntPtr]::Zero,[IntPtr]::Zero)|Out-Null}}



