$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
Add-Type -Path (Join-Path $PSScriptRoot UiProbe.cs)
$exe=(Resolve-Path 'release-v2.3.7/小杨电脑优化.exe').Path
$dir=(New-Item -ItemType Directory -Force 'samples/V237发布入口').FullName
$timer=[Diagnostics.Stopwatch]::StartNew()
$p=Start-Process -FilePath $exe -ArgumentList ('"'+$dir+'"') -PassThru
function Measure-State($name){
 $p.Refresh();$cpu=$p.TotalProcessorTime;$clock=[Diagnostics.Stopwatch]::StartNew()
 Start-Sleep -Seconds 7
 $p.Refresh()
 "$name workingSetMiB=$([Math]::Round($p.WorkingSet64/1MB,1)) CPUPercentAllCores=$([Math]::Round(100*($p.TotalProcessorTime-$cpu).TotalSeconds/$clock.Elapsed.TotalSeconds/[Environment]::ProcessorCount,3)) logicalProcessors=$([Environment]::ProcessorCount)"
}
try {
 do {Start-Sleep -Milliseconds 40;$w=[UiProbe]::Window($p.Id,'小杨电脑优化')}while($w -eq [IntPtr]::Zero -and $timer.Elapsed.TotalSeconds -lt 12)
 if($w -eq [IntPtr]::Zero){throw 'no visible home'}
 "startupToWindowMs=$($timer.ElapsedMilliseconds)"
 Measure-State 'idle'
 [UiProbe]::Click($w,'资源监控')
 $ready=[Diagnostics.Stopwatch]::StartNew();while([UiProbe]::Window($p.Id,'资源监控') -eq [IntPtr]::Zero -and $ready.Elapsed.TotalSeconds -lt 12){Start-Sleep -Milliseconds 70}
 if([UiProbe]::Window($p.Id,'资源监控') -eq [IntPtr]::Zero){throw 'monitor window missing'}
 Measure-State 'visible-monitor'
 [UiProbe]::Click($w,'资源监控')
 Start-Sleep -Milliseconds 400
 [UiProbe]::Click($w,'一键扫描')
 $clock=[Diagnostics.Stopwatch]::StartNew()
 do{Start-Sleep -Milliseconds 35;$labels=[UiProbe]::Labels($w)}while($labels -notcontains '取消扫描' -and $clock.Elapsed.TotalSeconds -lt 8)
 if($labels -contains '取消扫描'){$p.Refresh();"scanWorkingSetMiB=$([math]::Round($p.WorkingSet64/1MB,1))";[UiProbe]::Click($w,'取消扫描')}
 [void][UiProbe]::PostMessage($w,16,[IntPtr]::Zero,[IntPtr]::Zero);$clock.Restart()
 if(!$p.WaitForExit(6000)){throw 'process did not exit'}
 "closeToProcessExitMs=$($clock.ElapsedMilliseconds) exitCode=$($p.ExitCode)"
}finally{if(!$p.HasExited){[void][UiProbe]::PostMessage($w,16,[IntPtr]::Zero,[IntPtr]::Zero)}}

