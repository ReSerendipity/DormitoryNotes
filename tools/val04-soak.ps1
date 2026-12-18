$adb = if ($env:ADB) { $env:ADB } else {
    $cmd = Get-Command adb -ErrorAction SilentlyContinue
    if ($cmd) { $cmd.Source } else { 'adb' }
}
$repo = Split-Path -Parent $PSScriptRoot
$dev = if ($env:ANDROID_SERIAL) { $env:ANDROID_SERIAL } else { 'dc57ebe3' }
$log = Join-Path $repo 'reports\_val04c-run.log'
"VAL04 start $(Get-Date -Format 'HH:mm:ss')" | Out-File -FilePath $log -Encoding utf8

# logcat 后台抓 godot 与崩溃
$cat = Start-Process -FilePath $adb -ArgumentList @('-s', $dev, 'logcat', '-v', 'time', '-s', 'godot:V', 'AndroidRuntime:E', 'libc:F') -RedirectStandardOutput (Join-Path $repo 'reports\_val04c-godot.log') -NoNewWindow -PassThru

function Snap([string]$name) {
    & $adb -s $dev shell screencap -p /sdcard/$name.png | Out-Null
    & $adb -s $dev pull /sdcard/$name.png (Join-Path $repo "reports\$name.png") | Out-Null
}

for ($i = 1; $i -le 10; $i++) {
    Start-Sleep -Seconds 60
    $thermal = (& $adb -s $dev shell dumpsys thermalservice | Select-String -Pattern 'Thermal Status|mStatus' | Select-Object -First 2) -join ' '
    $temp = & $adb -s $dev shell dumpsys battery | Select-String -Pattern 'temperature'
    $focus = (& $adb -s $dev shell dumpsys activity activities | Select-String -Pattern 'topResumedActivity' | Select-Object -First 1)
    "VAL04 t=$($i)m thermal=$thermal battery=$($temp -join '') top=$($focus -join '')" | Out-File -FilePath $log -Append -Encoding utf8
    if ($i -eq 1 -or $i -eq 5 -or $i -eq 10) { Snap ("val04c-shot-" + $i + "m") }
}

# 收尾：帧统计 + 截图 + 结束进程
& $adb -s $dev shell dumpsys gfxinfo com.reserendipity.dormitorynotes > (Join-Path $repo 'reports\_val04c-gfxinfo.txt')
Snap 'val04c-shot-final'
Stop-Process -Id $cat.Id -Force
"VAL04 done $(Get-Date -Format 'HH:mm:ss')" | Out-File -FilePath $log -Append -Encoding utf8
