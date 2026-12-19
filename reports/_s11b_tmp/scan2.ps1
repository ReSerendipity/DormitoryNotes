Add-Type -AssemblyName System.Drawing
$path = "C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png"
$bmp = New-Object System.Drawing.Bitmap($path)
$w = $bmp.Width; $h = $bmp.Height
$rect = New-Object System.Drawing.Rectangle(0,0,$w,$h)
$data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$bytes = New-Object byte[] ($data.Stride * $h)
[System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $bytes.Length)
$bmp.UnlockBits($data)
function Lum($x,$y) {
  $i = $y * $data.Stride + $x * 4
  $b = $bytes[$i]; $g = $bytes[$i+1]; $r = $bytes[$i+2]
  return [int](0.299*$r + 0.587*$g + 0.114*$b)
}
foreach ($cx in 862, 960, 1058) {
  Write-Output "== column x=$cx dark intervals (lum<110) =="
  $inDark = $false; $start = 0
  for ($y = 60; $y -lt 700; $y++) {
    $d = (Lum $cx $y) -lt 110
    if ($d -and -not $inDark) { $inDark = $true; $start = $y }
    elseif (-not $d -and $inDark) { $inDark = $false; if ($y - $start -ge 3) { "{0}..{1}" -f $start, ($y-1) } }
  }
  if ($inDark) { "{0}..699" -f $start }
}
