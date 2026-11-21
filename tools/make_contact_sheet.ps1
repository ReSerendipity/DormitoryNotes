param(
    [string]$Out,
    [int]$Cols,
    [int]$CellW,
    [int]$CellH,
    [string]$Title,
    [string[]]$Items  # "path|caption"
)

Add-Type -AssemblyName System.Drawing

$rows = [math]::Ceiling($Items.Count / $Cols)
$pad = 8
$labelH = 28
$titleH = 44
$W = $Cols * $CellW + ($Cols + 1) * $pad
$H = $titleH + $rows * ($CellH + $labelH + $pad) + $pad

$bmp = New-Object System.Drawing.Bitmap($W, $H)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'HighQuality'
$g.InterpolationMode = 'HighQualityBicubic'
$g.Clear([System.Drawing.Color]::FromArgb(18, 19, 22))

$titleFont = New-Object System.Drawing.Font("Microsoft YaHei", 16, [System.Drawing.FontStyle]::Bold)
$labelFont = New-Object System.Drawing.Font("Microsoft YaHei", 9)
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(235, 235, 235))
$grey = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(170, 170, 175))

$g.DrawString($Title, $titleFont, $white, 12, 10)

for ($i = 0; $i -lt $Items.Count; $i++) {
    $col = $i % $Cols
    $row = [math]::Floor($i / $Cols)
    $x = $pad + $col * ($CellW + $pad)
    $y = $titleH + $row * ($CellH + $labelH + $pad)

    $spec = $Items[$i]
    $parts = $spec.Split('|')
    $path = $parts[0]
    $caption = if ($parts.Count -gt 1) { $parts[1] } else { [System.IO.Path]::GetFileNameWithoutExtension($path) }

    if (Test-Path -LiteralPath $path) {
        $img = [System.Drawing.Image]::FromFile($path)
        $g.DrawImage($img, $x, $y, $CellW, $CellH)
        $img.Dispose()
    } else {
        $g.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(60, 30, 30))), $x, $y, $CellW, $CellH)
    }
    $g.DrawString($caption, $labelFont, $grey, $x + 2, $y + $CellH + 4)
}

$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
Write-Output "saved $Out ($W x $H)"
