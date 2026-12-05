$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
Add-Type -Path (Join-Path $PSScriptRoot UiProbe.cs)
$exe=(Resolve-Path 'release-v2\小杨电脑优化.exe').Path
function Click-Button($proc,$name){
 [UiProbe]::Click([UiProbe]::Window($proc.Id,"小杨电脑优化"),$name)
}
function Measure-Interval($proc,$label){
 $proc.Refresh();$start=$proc.TotalProcessorTime.TotalMilliseconds;$watch=[Diagnostics.Stopwatch]::StartNew()
 Start-Sleep -Seconds 9
 $proc.Refresh();$cpu=($proc.TotalProcessorTime.TotalMilliseconds-$start)/$watch.Elapsed.TotalMilliseconds*100/[Environment]::ProcessorCount
 "$label wsMiB=$([math]::Round($proc.WorkingSet64/1MB,2)) cpuPct=$([math]::Round($cpu,4)) logicalCPU=$([Environment]::ProcessorCount)"
}
$watch=[Diagnostics.Stopwatch]::StartNew()
$p=Start-Process -FilePath $exe -PassThru
try{
 if(!$p.WaitForInputIdle(15000)){throw 'startup timeout'}
 while([UiProbe]::Window($p.Id,"小杨电脑优化") -eq [IntPtr]::Zero -and $watch.ElapsedMilliseconds -lt 15000){Start-Sleep -Milliseconds 20;$p.Refresh()}
 "startupMs=$($watch.ElapsedMilliseconds) title=$($p.MainWindowTitle)"
 Start-Sleep -Seconds 3
 Measure-Interval $p idle
 Click-Button $p '资源监控'
 Start-Sleep -Seconds 3
 Measure-Interval $p monitor
 $widget=[UiProbe]::Window($p.Id,"资源监控");if($widget -eq [IntPtr]::Zero){throw "widget missing"};[UiProbe]::Labels($widget)
 (Get-Counter '\GPU Adapter Memory(*)\Dedicated Usage','\GPU Adapter Memory(*)\Shared Usage').CounterSamples | Select InstanceName,RawValue
 Click-Button $p '资源监控'
 [UiProbe]::PostMessage([UiProbe]::Window($p.Id,"小杨电脑优化"),16,[IntPtr]::Zero,[IntPtr]::Zero)|Out-Null
 if(!$p.WaitForExit(6000)){throw 'exit timeout'}
 'normal exit verified'
}finally{if(!$p.HasExited){$p.Kill()}}
$sample=Join-Path $PSScriptRoot 'samples\perf'
[void][IO.Directory]::CreateDirectory($sample)
for($i=0;$i -lt 2400;$i++){[IO.File]::WriteAllText((Join-Path $sample "$i.txt"),'isolated')}
$p=Start-Process -FilePath $exe -ArgumentList ('"'+$sample+'"') -PassThru
try{
 [void]$p.WaitForInputIdle(15000)
 Start-Sleep -Seconds 2
 Click-Button $p '▥    重复文件清理'
 Start-Sleep -Milliseconds 200
 Click-Button $p '开始扫描'
 Start-Sleep -Milliseconds 400
 $p.Refresh();"scanSampleFiles=2400 peakProcessMiB=$([math]::Round($p.PeakWorkingSet64/1MB,2))"
 Click-Button $p '取消任务'
 Start-Sleep -Seconds 2
 [UiProbe]::Labels([UiProbe]::Window($p.Id,"小杨电脑优化")) | Where-Object {$_ -eq "已取消"}
 [UiProbe]::PostMessage([UiProbe]::Window($p.Id,"小杨电脑优化"),16,[IntPtr]::Zero,[IntPtr]::Zero)|Out-Null
 if(!$p.WaitForExit(6000)){throw 'scan exit timeout'}
}finally{if(!$p.HasExited){$p.Kill()}}
