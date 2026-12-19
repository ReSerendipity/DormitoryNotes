# 历史大文件 / LFS 迁移脚本（2026-12-19 新增；当日已在本地 main 执行过一次）
#
# 现状（2026-12-19 执行后）：
#   - `.gitattributes` 已配置资产类大二进制的 LFS 规则：未来新增/再次提交的
#     png/jpg/glb/fbx/blend/wav/ogg/mp3/ttf/otf 自动走 LFS。
#   - `main` 重写时全部 617 个提交中的 1302 个资产二进制（png 1000 / glb 202 / jpg 34 /
#     fbx 33 / blend 33）已转为 Git LFS 指针，实体存放在 `.git/lfs/objects`（约 1.9 GiB）；
#     工作树需 `git lfs checkout` 还原实体（未还原时是 132 字节指针文本）。
#   - 远端 `origin/main` 仍是旧的非 LFS 历史；未 push，同步需人工 force push 且协作者重新克隆。
#   - 本地旧历史备份分支：`backup/pre-dco-20261219`（重写前旧 hash 历史）。
#   - 注意：`git lfs migrate import` 会一并改写所有指向被迁移提交的本地 ref，
#     预先 `git branch` 建的备份分支也会被移到迁移后提交；脚本改为迁移前
#     `git bundle create` 到 `.git/` 做完整备份。首次执行时旧版脚本创建的
#     `backup/pre-lfs-20261219-201821` 同样被改写，已删除。
#
# 用法（仅用于需要把尚未迁移的历史转为 LFS 时）：
#   powershell -File tools/migrate_to_lfs.ps1 -Analyze
#       只读分析：调用 python -m git_filter_repo --analyze，报告写
#       .git/filter-repo/analysis/（需先安装 git-filter-repo 包；可用 pip install git-filter-repo）。
#
#   powershell -File tools/migrate_to_lfs.ps1 -Execute
#       显式执行历史重写：先 `git bundle create .git/pre-lfs-backup-<时间戳>.bundle --all`
#       做完整备份，再用 `git lfs migrate import --include-ref=refs/heads/main` 把 main 历史中的
#       资产二进制迁入 LFS，随后 `git lfs checkout` 还原工作树、reflog expire + gc 收缩本地 .git。
#       不可逆；不会 push。
#
#   powershell -File tools/migrate_to_lfs.ps1 -Execute -StripBigBlobsMB 20
#       先额外用 git filter-repo 删除历史中大于 20MB 且不在 LFS 规则内的对象，再迁移 LFS。
#
# 执行后的手工步骤（脚本不自动做）：
#   1. `git log --oneline --stat`、`git lfs ls-files`、`git lfs fsck` 抽查；确认无误。
#   2. 由于历史 hash 全部改变，远端必须 force push（例：`git push --force-with-lease origin main`），
#      且所有协作者需要重新克隆；远端仓库不可逆。执行前先与协作者确认。
#   3. 回退：完整备份在 `.git/pre-lfs-backup-<时间戳>.bundle`，可 `git clone <bundle> <dir>` 恢复；
#      不要依赖迁移后仍指向新历史的 `backup/*` 分支。
#
# 注意：`git filter-repo` 在 PATH 无命令时可用 `python -m git_filter_repo`；
# 本脚本 -Analyze 与 -StripBigBlobsMB 自动优先用模块方式。
param(
    [switch]$Analyze,
    [switch]$Execute,
    [int]$StripBigBlobsMB = 0
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$includePatterns = @('*.png', '*.jpg', '*.jpeg', '*.glb', '*.fbx', '*.blend', '*.wav', '*.ogg', '*.mp3', '*.ttf', '*.otf')
$includeArg = $includePatterns -join ','

function Get-PythonExe {
    if ($env:PYTHON_BIN) { return $env:PYTHON_BIN }
    $cmd = Get-Command python -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

function Invoke-FilterRepo([string[]]$filterArgs) {
    $py = Get-PythonExe
    $direct = Get-Command git-filter-repo -ErrorAction SilentlyContinue
    if ($direct) {
        & $direct.Source @filterArgs
    } elseif ($py) {
        & $py -m git_filter_repo @filterArgs
    } else {
        throw '未找到 git-filter-repo（需 pip install git-filter-repo 或设置 PYTHON_BIN）'
    }
    if ($LASTEXITCODE -ne 0) { throw "git-filter-repo 失败（exit=$LASTEXITCODE）" }
}

if ($Analyze -and $Execute) {
    throw '不能同时使用 -Analyze 与 -Execute'
}

if ($Analyze) {
    $report = Join-Path $root '.git\filter-repo\analysis'
    if (Test-Path $report) { Remove-Item -Recurse -Force $report }
    Invoke-FilterRepo @('--analyze', '--force', '--report-dir', $report)
    Write-Host "[migrate-lfs] 分析报告：$report"
    Write-Host '[migrate-lfs] 重点关注 path-all-sizes.txt / blob-shas-and-paths.txt；确认后再决定是否 -Execute。'
    exit 0
}

if (-not $Execute) {
    Write-Host '[migrate-lfs] dry-run（未执行任何修改）。参数：'
    Write-Host '  -Analyze               只读分析历史大对象（python -m git_filter_repo --analyze）'
    Write-Host '  -Execute               备份 bundle + git lfs migrate import --include-ref=refs/heads/main + git lfs checkout + 本地 gc（不改远端）'
    Write-Host "  -StripBigBlobsMB <N>   先经 git filter-repo 删除历史 > N MB 的非 LFS 对象（需与 -Execute 同用）"
    Write-Host "[migrate-lfs] LFS 范围：$includeArg"
    Write-Host '[migrate-lfs] 详情见本脚本头注释。'
    exit 0
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw '找不到 git' }
$lfs = Get-Command git-lfs -ErrorAction SilentlyContinue
if (-not $lfs) { throw '找不到 git-lfs（先安装 Git LFS 并执行 git lfs install）' }

$dirty = & git status --porcelain 2>$null
if ($LASTEXITCODE -ne 0) { throw 'git status 失败' }
if ($dirty) { throw '工作树不干净，拒绝重写历史；请先提交或清理本地改动' }

$targetRef = 'refs/heads/main'
$branch = (& git rev-parse --abbrev-ref HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $branch -ne 'main') { throw "当前分支是 $branch；仅允许在 main 上执行 LFS 历史迁移" }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$bundle = Join-Path $root ".git\pre-lfs-backup-$stamp.bundle"
Write-Host "[migrate-lfs] git bundle create $bundle --all …"
& git bundle create $bundle --all
if ($LASTEXITCODE -ne 0) {
    Write-Host '[migrate-lfs] 创建备份 bundle 失败；未执行迁移' -ForegroundColor Red
    exit 1
}
Write-Host "[migrate-lfs] 备份 bundle：$bundle"

if ($StripBigBlobsMB -gt 0) {
    Write-Host "[migrate-lfs] git filter-repo 删除 main 历史 > ${StripBigBlobsMB}MB 对象 …"
    Invoke-FilterRepo @('--force', '--refs', $targetRef, '--strip-blobs-bigger-than', "${StripBigBlobsMB}M")
}

Write-Host "[migrate-lfs] git lfs migrate import --include-ref=$targetRef --include=$includeArg …"
& git lfs migrate import "--include-ref=$targetRef" "--include=$includeArg"
if ($LASTEXITCODE -ne 0) {
    Write-Host "[migrate-lfs] 失败；未 push。可用备份 bundle 恢复：git clone `"$bundle`" <dir>" -ForegroundColor Red
    exit 1
}

Write-Host '[migrate-lfs] git lfs checkout 还原工作树实体 …'
& git lfs checkout
if ($LASTEXITCODE -ne 0) {
    Write-Host '[migrate-lfs] git lfs checkout 失败；请手工执行 git lfs checkout' -ForegroundColor Red
    exit 1
}

& git reflog expire --expire=now --all
& git gc --prune=now
if ($LASTEXITCODE -ne 0) {
    Write-Host '[migrate-lfs] gc 失败（历史已迁移，可手工执行 git gc --prune=now）' -ForegroundColor Yellow
}

Write-Host "[migrate-lfs] 完成。未 push；备份 bundle：$bundle；确认后手工 force push（见脚本头注释）。" -ForegroundColor Green
exit 0
