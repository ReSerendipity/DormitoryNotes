Add-Type -AssemblyName System.Drawing
$src = [System.Drawing.Image]::FromFile("C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png")
$dir = "C:\Users\<user>\repo\DormitoryNotes\reports\_s11b_tmp"
$r = @{ n = "K_center_col_full"; x = 905; y = 60; w = 130; h = 640; scale = 3 }
$bmp = New-Object System.Drawing.Bitmap ([int]($r.w*$r.scale), [int]($r.h*$r.scale))
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$g.DrawImage($src, (New-Object System.Drawing.Rectangle(0,0,[int]($r.w*$r.scale),[int]($r.h*$r.scale))), (New-Object System.Drawing.Rectangle([int]$r.x,[int]$r.y,[int]$r.w,[int]$r.h)), [System.Drawing.GraphicsUnit]::Pixel)
$g.Dispose(); $bmp.Save((Join-Path $dir ($r.n+".png")), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose(); $src.Dispose()
