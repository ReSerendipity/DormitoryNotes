# 参考图 vs 实机图的成对对比版（保持宽高比，不拉伸）。
# make_contact_sheet.ps1 是等尺寸九宫格，参考图与 16:9 截图比例不同，硬拉会失真；
# 本脚本按「左参考 / 右实机」两列一行的配对排版，每张按自身比例缩放进格子。
param(
    [string]$Out,
    [int]$CellW = 560,
    [int]$CellH = 380,
    [string]$Title,
    [string[]]$Pairs   # "refPath|shotPath|caption"
)

Add-Type -AssemblyName System.Drawing

$rows = $Pairs.Count
$pad = 8
$labelH = 26
$titleH = 44
$cols = 2
$W = $cols * $CellW + ($cols + 1) * $pad
$H = $titleH + $rows * ($CellH + $labelH + $pad) + $pad

$bmp = New-Object System.Drawing.Bitmap($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'HighQuality'
$g.InterpolationMode = 'HighQualityBicubic'
$g.Clear([System.Drawing.Color]::FromArgb(18, 19, 22))

$titleFont = New-Object System.Drawing.Font("Microsoft YaHei", 16, [System.Drawing.FontStyle]::Bold)
$labelFont = New-Object System.Drawing.Font("Microsoft YaHei", 10)
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 235, 235))
$grey = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(170, 170, 175))

$g.DrawString($Title, $titleFont, $white, 12, 10)

function Draw-Fit($path, $x, $y, $label) {
    if (-not (Test-Path -LiteralPath $path)) {
        $g.DrawString("(缺图) $label", $labelFont, $grey, $x + 6, $y + 6)
        return
    }
    $img = [System.Drawing.Image]::FromFile($path)
    $sw = $img.Width; $sh = $img.Height
    $scale = [math]::Min($CellW / $sw, $CellH / $sh)
    $dw = [int]($sw * $scale); $dh = [int]($sh * $scale)
    $dx = $x + [int](($CellW - $dw) / 2); $dy = $y + [int](($CellH - $dh) / 2)
    $g.DrawImage($img, $dx, $dy, $dw, $dh)
    $img.Dispose()
}

for ($i = 0; $i -lt $Pairs.Count; $i++) {
    $parts = $Pairs[$i].Split('|')
    $y = $titleH + $i * ($CellH + $labelH + $pad)

    Draw-Fit $parts[0] ($pad) $y "参考"
    Draw-Fit $parts[1] ($pad + $CellW + $pad) $y "实机"

    $caption = if ($parts.Count -gt 2) { $parts[2] } else { "第 $($i + 1) 组" }
    $g.DrawString("参考：$caption", $labelFont, $grey, $pad + 2, $y + $CellH + 3)
    $g.DrawString("实机：$caption", $labelFont, $grey, $pad + $CellW + $pad + 2, $y + $CellH + 3)
}

$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
Write-Output "saved $Out ($W x $H)"
