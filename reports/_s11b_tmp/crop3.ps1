Add-Type -AssemblyName System.Drawing
$src = [System.Drawing.Image]::FromFile("C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png")
$dir = "C:\Users\<user>\repo\DormitoryNotes\reports\_s11b_tmp"
# 中央竖带（含 x=-14 窗列）全高，放大 3 倍
$r = @{ n = "G_central_band"; x = 800; y = 60; w = 320; h = 660; scale = 3 }
$bmp = New-Object System.Drawing.Bitmap ([int]($r.w * $r.scale), [int]($r.h * $r.scale))
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$dest = New-Object System.Drawing.Rectangle (0, 0, [int]($r.w * $r.scale), [int]($r.h * $r.scale))
$srcrect = New-Object System.Drawing.Rectangle ([int]$r.x, [int]$r.y, [int]$r.w, [int]$r.h)
$g.DrawImage($src, $dest, $srcrect, [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose()
$bmp.Save((Join-Path $dir ($r.n + ".png")), [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
$src.Dispose()
Get-ChildItem $dir -Filter G_*.png | Select-Object Name, Length
