Add-Type -AssemblyName System.Drawing
$dir = "C:\Users\<user>\repo\DormitoryNotes\reports\_s11b_tmp"
$pairs = @(
  @{ n = "H_s10_central"; f = "C:\Users\<user>\repo\DormitoryNotes\reports\_before\s10-south-facade-0900.png"; x = 800; y = 60; w = 320; h = 660 },
  @{ n = "I_s11_central"; f = "C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png"; x = 800; y = 60; w = 320; h = 660 }
)
foreach ($r in $pairs) {
  $src = [System.Drawing.Image]::FromFile($r.f)
  $bmp = New-Object System.Drawing.Bitmap ([int]$r.w, [int]$r.h)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $dest = New-Object System.Drawing.Rectangle (0, 0, [int]$r.w, [int]$r.h)
  $srcrect = New-Object System.Drawing.Rectangle ([int]$r.x, [int]$r.y, [int]$r.w, [int]$r.h)
  $g.DrawImage($src, $dest, $srcrect, [System.Drawing.GraphicsUnit]::Pixel)
  $g.Dispose(); $bmp.Save((Join-Path $dir ($r.n + ".png")), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose(); $src.Dispose()
}
Get-ChildItem $dir -Filter [HI]_*.png | Select-Object Name, Length
