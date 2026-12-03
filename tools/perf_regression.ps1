<#
.SYNOPSIS
  PC 端性能回归门禁：跑 N 次 --p1perf，取 frame_ms 中位数，和基线比。

.DESCRIPTION
  --p22-perf 在本机当前场景里会卡在场景构建之后不再前进（见 FINAL §九·4），
  所以这里改用能自行退出的 --p1perf：它同机位（21:30 night-mainblock）量 240 帧墙钟均值，
  同时打印 dc / prim / vram，可当「整帧是否退化」的粗门禁。

  基线文件默认 tools/perf_baseline.json，第一次用 -UpdateBaseline 生成；
  之后默认允许 +8% 漂移（帧时受机器负载影响，别把阈值压到 3% 以内，否则天天红）。

.EXAMPLE
  pwsh -File tools/perf_regression.ps1 -UpdateBaseline
  pwsh -File tools/perf_regression.ps1 -Runs 3
#>
param(
    [int]$Runs = 3,
    [switch]$UpdateBaseline,
    [string]$BaselineFile = "tools/perf_baseline.json",
    [double]$TolerancePct = 8.0,
    [int]$TimeoutSec = 180
)

$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent
Set-Location $repo

$env:DOTNET_ROOT = "$env:USERPROFILE\.dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:DOTNET_ROLL_FORWARD = "LatestMajor"

$godot = [Environment]::ExpandEnvironmentVariables(
    "%USERPROFILE%\TODO\tools\godot-4.7.2-mono\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe")
if (-not (Test-Path -LiteralPath $godot)) {
    Write-Host "PERF_GATE_ERROR godot not found: $godot"
    exit 2
}

$outDir = Join-Path $repo "reports"
if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

$samples = @()
for ($i = 1; $i -le $Runs; $i++) {
    $out = Join-Path $outDir "_perf_gate_$i.out.txt"
    $err = Join-Path $outDir "_perf_gate_$i.err.txt"
    Remove-Item -LiteralPath $out, $err -ErrorAction SilentlyContinue

    $sw = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath $godot -ArgumentList '--path', '.', '--', '--p1perf' `
        -RedirectStandardOutput $out -RedirectStandardError $err -PassThru
    while (-not $p.HasExited -and $sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        Start-Sleep -Milliseconds 500
    }
    if (-not $p.HasExited) {
        $p.Kill()
        Write-Host "PERF_GATE_ERROR run $i timeout after ${TimeoutSec}s"
        exit 2
    }
    if ($p.ExitCode -ne 0) {
        Write-Host "PERF_GATE_ERROR run $i exit=$($p.ExitCode) (see $out / $err)"
        exit 2
    }

    $line = Select-String -Path $out -Pattern '^P1PERF frame_ms=' | Select-Object -Last 1
    if (-not $line) {
        Write-Host "PERF_GATE_ERROR run $i printed no P1PERF line (see $out)"
        exit 2
    }
    $m = [regex]::Match($line.Line,
        '^P1PERF frame_ms=([\d.]+) dc=(\d+) prim=(\d+) vram_mb=(\d+)')
    if (-not $m.Success) {
        Write-Host "PERF_GATE_ERROR run $i unparsable: $($line.Line)"
        exit 2
    }
    $samples += [pscustomobject]@{
        frame_ms = [double]$m.Groups[1].Value
        dc       = [int]$m.Groups[2].Value
        prim     = [int64]$m.Groups[3].Value
        vram_mb  = [int]$m.Groups[4].Value
    }
    Write-Host ("  run {0}: frame_ms={1:F2} dc={2} prim={3} vram={4}MB" -f `
        $i, $samples[-1].frame_ms, $samples[-1].dc, $samples[-1].prim, $samples[-1].vram_mb)
}

$median = ($samples.frame_ms | Sort-Object)[[int][math]::Floor($samples.Count / 2)]
$dc = ($samples.dc | Sort-Object)[[int][math]::Floor($samples.Count / 2)]
$prim = ($samples.prim | Sort-Object)[[int][math]::Floor($samples.Count / 2)]
$vram = ($samples.vram_mb | Sort-Object)[[int][math]::Floor($samples.Count / 2)]

if ($UpdateBaseline -or -not (Test-Path -LiteralPath $BaselineFile)) {
    $doc = [ordered]@{
        frame_ms      = [math]::Round($median, 2)
        dc            = $dc
        prim          = $prim
        vram_mb       = $vram
        tolerance_pct = $TolerancePct
        taken_at      = (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
        note          = "--p1perf 21:30 night-mainblock, 240 frames wall clock; refresh after big content lands"
    }
    $doc | ConvertTo-Json | Set-Content -LiteralPath $BaselineFile -Encoding utf8
    Write-Host ("PERF_GATE_BASELINE median={0:F2}ms dc={1} prim={2} vram={3}MB -> {4}" -f `
        $median, $dc, $prim, $vram, $BaselineFile)
    exit 0
}

$base = Get-Content -LiteralPath $BaselineFile -Raw | ConvertFrom-Json
$baseMs = [double]$base.frame_ms
$limit = $baseMs * (1.0 + $TolerancePct / 100.0)
$delta = ($median - $baseMs) / $baseMs * 100.0

if ($median -gt $limit) {
    Write-Host ("PERF_GATE_FAIL median={0:F2}ms base={1:F2}ms {2:+0.0;-0.0}% limit=+{3:F0}% dc={4} prim={5} vram={6}MB" -f `
        $median, $baseMs, $delta, $TolerancePct, $dc, $prim, $vram)
    exit 1
}

Write-Host ("PERF_GATE_PASS median={0:F2}ms base={1:F2}ms {2:+0.0;-0.0}% dc={3} prim={4} vram={5}MB" -f `
    $median, $baseMs, $delta, $dc, $prim, $vram)
exit 0
