# 四条基线一键复跑（2026-12-12）
# 用法：powershell -File tools/verify.ps1 [-SkipHeadless]
# 退出码：0 全过；1 有失败；2 环境缺失（dotnet/Godot 找不到）
param(
    [switch]$SkipHeadless
)

# 注意：Windows PowerShell 5.1 会把原生命令的 stderr 当成 ErrorRecord；
# 用 Stop 会在 Godot 打 WARNING 时直接终止，故这里只记录、由退出码/PASS 行判定。
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$dotnetRoot = Join-Path $env:USERPROFILE '.dotnet'
if (Test-Path (Join-Path $dotnetRoot 'dotnet.exe')) {
    $env:DOTNET_ROOT = $dotnetRoot
    $env:PATH = "$dotnetRoot;$env:PATH"
    $dotnet = Join-Path $dotnetRoot 'dotnet.exe'
} else {
    $dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue).Source
}
if (-not $dotnet) {
    Write-Host '[verify] 找不到 dotnet（本机 per-user SDK 在 ~/.dotnet）' -ForegroundColor Red
    exit 2
}

function Invoke-Step([string]$name, [scriptblock]$body) {
    Write-Host "`n[verify] ==== $name ====" -ForegroundColor Cyan
    & $body
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[verify] FAIL: $name (exit $LASTEXITCODE)" -ForegroundColor Red
        exit 1
    }
}

Invoke-Step 'Rebuild' {
    & $dotnet build DormitoryNotesGodot.csproj -t:Rebuild
}
if ($LASTEXITCODE -ne 0) { exit 1 }

Invoke-Step 'xUnit' {
    & $dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo
}

if (-not $SkipHeadless) {
    $godot = $env:GODOT_BIN
    if (-not $godot) {
        $godot = Join-Path $env:USERPROFILE 'TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    }
    if (-not (Test-Path $godot)) {
        Write-Host "[verify] 找不到 Godot console：$godot（可用 GODOT_BIN 指定）" -ForegroundColor Red
        exit 2
    }

    $log = Join-Path $env:TEMP ('dn-verify-' + [guid]::NewGuid().ToString('N') + '.log')
    $errLog = "$log.err"
    Write-Host "`n[verify] ==== headless（自检 + 审计，约 2.5 分钟）====" -ForegroundColor Cyan
    # 用 Start-Process 分离 stdout/stderr：PS 5.1 的 *> 会把 Godot 的 WARNING 当 ErrorRecord 混进日志
    $proc = Start-Process -FilePath $godot `
        -ArgumentList @('--headless', '--path', '.', '--quit-after', '30000') `
        -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $log -RedirectStandardError $errLog
    $selfTestExit = $proc.ExitCode
    $text = (Get-Content $log -Raw) + "`n" + (Get-Content $errLog -Raw)
    $spike = $text -match 'SPIKE_PASS built=\d+ waypoints=\d+'
    $p1a = $text -match 'P1A_PASS checks=\d+'
    if (-not ($spike -and $p1a)) {
        Write-Host "[verify] FAIL: headless 缺 SPIKE_PASS 或 P1A_PASS（exit=$selfTestExit，日志 $log）" -ForegroundColor Red
        Select-String -Path $log -Pattern 'P1A_FAIL|FAIL|ERROR' | Select-Object -Last 10
        exit 1
    }
    Select-String -Path $log -Pattern 'SPIKE_PASS|P1A_PASS' | ForEach-Object { Write-Host $_.Line }
    Write-Host "[verify] headless 警告数：$((Select-String -Path $errLog -Pattern '^WARNING:').Count)"

    $auditLog = Join-Path $env:TEMP ('dn-audit-' + [guid]::NewGuid().ToString('N') + '.log')
    $auditErr = "$auditLog.err"
    $auditProc = Start-Process -FilePath $godot `
        -ArgumentList @('--headless', '--path', '.', '--', '--audit') `
        -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $auditLog -RedirectStandardError $auditErr
    $auditExit = $auditProc.ExitCode
    $auditText = (Get-Content $auditLog -Raw) + "`n" + (Get-Content $auditErr -Raw)
    if ($auditExit -ne 0 -or $auditText -notmatch 'SCENE_AUDIT_PASS .*failures=0') {
        Write-Host "[verify] FAIL: 场景审计（exit=$auditExit，日志 $auditLog）" -ForegroundColor Red
        Select-String -Path $auditLog -Pattern 'SCENE_AUDIT' | Select-Object -Last 5
        exit 1
    }
    Select-String -Path $auditLog -Pattern 'SCENE_AUDIT_PASS' | ForEach-Object { Write-Host $_.Line }
}

Write-Host "`n[verify] ALL PASS" -ForegroundColor Green
exit 0
