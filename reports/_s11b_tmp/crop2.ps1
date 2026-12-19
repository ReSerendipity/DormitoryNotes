Add-Type -AssemblyName System.Drawing
$src = [System.Drawing.Image]::FromFile("C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png")
$dir = "C:\Users\<user>\repo\DormitoryNotes\reports\_s11b_tmp"
$regions = @(
  @{ n = "D_center_wide"; x = 760; y = 60;  w = 420;  h = 640 },
  @{ n = "E_left_pilaster_wide"; x = 480; y = 60; w = 320; h = 640 },
  @{ n = "F_right_pilaster_wide"; x = 1140; y = 60; w = 320; h = 640 }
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
