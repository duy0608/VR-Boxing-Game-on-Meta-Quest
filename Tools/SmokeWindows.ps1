# Test the actual packaged player on Windows without logging into a real user account.
param([switch]$Online)
$ErrorActionPreference = 'Stop'
$base = Join-Path $env:RUNNER_TEMP 'ximi-test'
$zip = Resolve-Path 'dist/Ximi-VR-Boxing-v3.0-Windows-x64.zip'
Expand-Archive -LiteralPath $zip -DestinationPath $base
$exe = Join-Path $base 'Ximi-VR-Boxing/Ximi-VR-Boxing.exe'
$log = Join-Path $base 'player.log'
$arguments = "-screen-fullscreen 0 -screen-width 960 -screen-height 680 -force-d3d11 -force-driver-type-warp -logFile ""$log"""
if ($Online) { $arguments += ' -ximi-online' }
$player = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -ArgumentList $arguments -PassThru
try {
    $deadline = (Get-Date).AddSeconds(70)
    $title = ''
    $ready = $false
    do {
        Start-Sleep -Seconds 2
        $player.Refresh()
        if ($player.HasExited) { break }
        $title = $player.MainWindowTitle
        if (Test-Path $log) {
            $ready = [bool](Select-String -SimpleMatch 'Ximi menu ready | Ximi-VR-Boxing | 3.0 | wss://ximi-vr-boxing.onrender.com/ws' -Path $log -Quiet)
        }
        if ($ready -and $title -ceq 'Ximi-VR-Boxing') { break }
    } while ((Get-Date) -lt $deadline)
    Write-Output "Player title = '$title'"
    if (!$ready -or $title -cne 'Ximi-VR-Boxing') { throw 'Could not verify product title and menu initialization.' }
    if ($Online) {
        $limit = (Get-Date).AddSeconds(105)
        do {
            $player.Refresh()
            if ($player.HasExited) { throw 'Player exited in the online lobby.' }
            if (Select-String -SimpleMatch 'Ximi Online | protocol 1 | Google ' -Path $log -Quiet) { break }
            Start-Sleep -Seconds 2
        } while ((Get-Date) -lt $limit)
        if (Select-String -SimpleMatch 'Ximi Online | protocol 1 | Google True' -Path $log -Quiet) {
            Write-Output 'PASS: live WebSocket handshake with Ximi Online, Google enabled'
        } else {
            Write-Output '::warning::Live Google lobby could not be confirmed. Check service availability.'
        }
    }
    Start-Sleep -Seconds 4
    $player.Refresh()
    if ($player.HasExited) { throw 'Windows player closed before menu validation.' }
    if (Select-String -Path $log -Pattern '(^|\s)\w+Exception:|Failed to load assembly|TypeLoadException|The referenced script .* is missing' -Quiet) {
        throw 'Unity reported a runtime error.'
    }
    Write-Output 'PASS: Windows x64 launch, player title, version, menu and default online endpoint'
} finally {
    if (Test-Path $log) { Get-Content -Path $log -Tail 60 }
    if (!$player.HasExited) { Stop-Process -Id $player.Id }
}
