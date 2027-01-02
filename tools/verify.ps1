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

$python = $env:PYTHON_BIN
if (-not $python) {
    $pyCmd = Get-Command python -ErrorAction SilentlyContinue
    if ($pyCmd) { $python = $pyCmd.Source }
}
if (-not $python) {
    Write-Host '[verify] 找不到 python（可用 PYTHON_BIN 指定）' -ForegroundColor Red
    exit 2
}

Invoke-Step 'Rebuild（含 Debug 自动构建 devtools/DevTools）' {
    & $dotnet build DormitoryNotesGodot.csproj -t:Rebuild
}
if ($LASTEXITCODE -ne 0) { exit 1 }

$devToolsDll = Join-Path $root '.godot\mono\temp\bin\Debug\DormitoryNotesDevTools.dll'
if (-not (Test-Path $devToolsDll)) {
    Write-Host "[verify] FAIL: 缺少 DevTools 程序集 $devToolsDll（主 csproj 的 Debug 构建未产出？）" -ForegroundColor Red
    exit 1
}

Invoke-Step 'xUnit' {
    & $dotnet test tests/DormitoryNotesGodot.Tests.csproj --nologo
}

Invoke-Step '代码几何门控' {
    & $python art\tools\check_no_code_geom.py
}

Invoke-Step '本地路径门控' {
    & $python tools\check_local_paths.py
}

# 发布边界门禁（2026-12-18 审查）：Release 输出不得出现 DevTools 程序集，主 DLL 也不得含工具类型。
# 防的是有人改坏 BuildDevTools 条件或把 devtools/ 又编回主程序集。
Invoke-Step '发布边界门禁（Release 不含 DevTools）' {
    & $dotnet build DormitoryNotesGodot.csproj -c Release --nologo
}
$releaseDir = Join-Path $root '.godot\mono\temp\bin\Release'
if (Test-Path (Join-Path $releaseDir 'DormitoryNotesDevTools.dll')) {
    Write-Host "[verify] FAIL: Release 输出包含 DormitoryNotesDevTools.dll（发布边界被破坏）" -ForegroundColor Red
    exit 1
}
$releaseDll = Join-Path $releaseDir 'DormitoryNotesGodot.dll'
if (-not (Test-Path $releaseDll)) {
    Write-Host "[verify] FAIL: 缺少 Release 主程序集 $releaseDll" -ForegroundColor Red
    exit 1
}
$releaseText = [System.Text.Encoding]::ASCII.GetString([System.IO.File]::ReadAllBytes($releaseDll))
foreach ($forbidden in @('SceneWiringAudit', 'P1aSelfTest', 'SpikeSelfTest', 'HeroQualityShot', 'QaFullJourney')) {
    if ($releaseText.Contains($forbidden)) {
        Write-Host "[verify] FAIL: Release 主程序集仍含工具类型 $forbidden" -ForegroundColor Red
        exit 1
    }
}
Write-Host '[verify] Release 边界 OK：无 DevTools.dll，主 DLL 无工具类型'

if (-not $SkipHeadless) {
    $godot = $env:GODOT_BIN
    if (-not $godot) {
        $godot = Join-Path $env:USERPROFILE 'TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
    }
    if (-not (Test-Path $godot)) {
        Write-Host "[verify] 找不到 Godot console：$godot（可用 GODOT_BIN 指定）" -ForegroundColor Red
        exit 2
    }

    # 新导入资产（GLB 等）后必须先跑 --import，headless 运行时才能 GD.Load 到导入产物。
    $importLog = Join-Path $env:TEMP ('dn-import-' + [guid]::NewGuid().ToString('N') + '.log')
    $importErr = "$importLog.err"
    Write-Host "`n[verify] ==== import（Godot 资产导入）====" -ForegroundColor Cyan
    $importProc = Start-Process -FilePath $godot `
        -ArgumentList @('--headless', '--path', '.', '--import') `
        -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $importLog -RedirectStandardError $importErr
    if ($importProc.ExitCode -ne 0) {
        Write-Host "[verify] FAIL: --import（exit=$($importProc.ExitCode)，日志 $importLog）" -ForegroundColor Red
        Get-Content $importErr -Tail 20
        exit 1
    }
    Write-Host '[verify] import OK'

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
    # 2027-01-02 跟更：北校区重排 P2-5 起宿舍走点扩为 7 个路标（原 4/4）——匹配任意 N/N 全过口径
    $dormWalk = $text -match 'DORM2F_WALK .*waypoints=(\d+)/\1'
    if (-not ($spike -and $p1a -and $dormWalk)) {
        Write-Host "[verify] FAIL: headless 缺 SPIKE_PASS/P1A_PASS/DORM2F_WALK（exit=$selfTestExit，日志 $log）" -ForegroundColor Red
        Select-String -Path $log -Pattern 'P1A_FAIL|DORM2F_WALK|FAIL|ERROR' | Select-Object -Last 10
        exit 1
    }
    Select-String -Path $log -Pattern 'SPIKE_PASS|P1A_PASS|DORM2F_WALK' | ForEach-Object { Write-Host $_.Line }
    Write-Host "[verify] headless 警告数：$((Select-String -Path $errLog -Pattern '^WARNING:').Count)"

    $auditLog = Join-Path $env:TEMP ('dn-audit-' + [guid]::NewGuid().ToString('N') + '.log')
    $auditErr = "$auditLog.err"
    $auditProc = Start-Process -FilePath $godot `
        -ArgumentList @('--headless', '--path', '.', '--', '--audit') `
        -NoNewWindow -Wait -PassThru `
        -RedirectStandardOutput $auditLog -RedirectStandardError $auditErr
    $auditExit = $auditProc.ExitCode
    $auditText = (Get-Content $auditLog -Raw) + "`n" + (Get-Content $auditErr -Raw)
    # 2027-01-02 销账制白名单（与 ci.yml「Scene wiring audit」同口径，用户拍板）：
    # P5-1 清账前旧宿舍 9 条旧账挂账，audit 退出码恒为 1——改断言
    # PASS 行在 + na=1（仅 AUD-582 永久 NA）+ failures 与 FAIL 行数一致 +
    # 无挂账清单（AUD-281/283/284/286/291/301/809）之外的新失败。
    # **P5-1 清账后收回为 failures=0 退出码门控，并删除本段白名单。**
    $knownFailIds = @('AUD-281', 'AUD-283', 'AUD-284', 'AUD-286', 'AUD-291', 'AUD-301', 'AUD-809')
    $failIds = [regex]::Matches($auditText, 'SCENE_AUDIT_FAIL\s+(AUD-\d+)') | ForEach-Object { $_.Groups[1].Value }
    $auditOk = $auditText -match 'SCENE_AUDIT_PASS checks=\d+ na=1 failures=(\d+)' `
        -and $failIds.Count -gt 0 `
        -and @($failIds | Where-Object { $knownFailIds -notcontains $_ }).Count -eq 0 `
        -and $failIds.Count -eq [int]$Matches[1]
    if (-not $auditOk) {
        Write-Host "[verify] FAIL: 场景审计（exit=$auditExit，日志 $auditLog）" -ForegroundColor Red
        Select-String -Path $auditLog -Pattern 'SCENE_AUDIT' | Select-Object -Last 5
        exit 1
    }
    Select-String -Path $auditLog -Pattern 'SCENE_AUDIT_PASS' | ForEach-Object { Write-Host $_.Line }
    Write-Host "[verify] audit 白名单断言 OK（known deferrals=$($failIds.Count) 条，P5-1 清账后收回）"
}

Write-Host "`n[verify] ALL PASS" -ForegroundColor Green
exit 0
