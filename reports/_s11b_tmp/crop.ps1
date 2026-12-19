Add-Type -AssemblyName System.Drawing
$src = [System.Drawing.Image]::FromFile("C:\Users\<user>\repo\DormitoryNotes\reports\s11-window-closeup-0900.png")
$dir = "C:\Users\<user>\repo\DormitoryNotes\reports\_s11b_tmp"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$regions = @(
  @{ n = "A_left_grid"; x = 0;   y = 60;  w = 780;  h = 940 },
  @{ n = "B_darkcol";   x = 880; y = 0;   w = 480;  h = 1080 },
  @{ n = "C_right";     x = 1230; y = 0;  w = 690;  h = 1080 }
)
foreach ($r in $regions) {
  $bmp = New-Object System.Drawing.Bitmap ([int]$r.w, [int]$r.h)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $dest = New-Object System.Drawing.Rectangle (0, 0, [int]$r.w, [int]$r.h)
  $srcrect = New-Object System.Drawing.Rectangle ([int]$r.x, [int]$r.y, [int]$r.w, [int]$r.h)
  $g.DrawImage($src, $dest, $srcrect, [System.Drawing.GraphicsUnit]::Pixel)
  $g.Dispose()
  $bmp.Save((Join-Path $dir ($r.n + ".png")), [System.Drawing.Imaging.ImageFormat]::Png)
  $bmp.Dispose()
}
$src.Dispose()
Get-ChildItem $dir -Filter *.png | Select-Object Name, Length
