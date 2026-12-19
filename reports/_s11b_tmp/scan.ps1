Add-Type -AssemblyName System.Drawing
function Scan($path, $label) {
  $bmp = New-Object System.Drawing.Bitmap($path)
  $w = $bmp.Width; $h = $bmp.Height
  $rect = New-Object System.Drawing.Rectangle(0,0,$w,$h)
  $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $bytes = New-Object byte[] ($data.Stride * $h)
  [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $bytes, 0, $bytes.Length)
  $bmp.UnlockBits($data)
  # 立面区域 y 90..650
  $y0 = 90; $y1 = 650
  $cols = @{}
  for ($y = $y0; $y -lt $y1; $y++) {
    for ($x = 0; $x -lt $w; $x++) {
      $i = $y * $data.Stride + $x * 4
      $b = $bytes[$i]; $g = $bytes[$i+1]; $r = $bytes[$i+2]
      $lum = [int](0.299*$r + 0.587*$g + 0.114*$b)
      if ($lum -lt 110) {
        if ($cols.ContainsKey($x)) { $cols[$x] = $cols[$x] + 1 } else { $cols[$x] = 1 }
      }
    }
  }
  $bmp.Dispose()
  Write-Output "== $label dark-pixel column peaks (x:count) =="
  # 聚合到 20px 桶
  $buckets = @{}
  foreach ($k in $cols.Keys) {
    $bk = [math]::Floor($k/20)*20
    if ($buckets.ContainsKey($bk)) { $buckets[$bk] = $buckets[$bk] + $cols[$k] } else { $buckets[$bk] = $cols[$k] }
  }
  $arr = @()
  foreach ($k in $buckets.Keys) { $arr += [pscustomobject]@{ x = $k; c = $buckets[$k] } }
  $arr | Sort-Object x | ForEach-Object { "{0,4} : {1}" -f $_.x, $_.c }
}
Scan "C:\Users\<user>\repo\DormitoryNotes\reports\_before\s10-south-facade-0900.png" "S10"
Scan "C:\Users\<user>\repo\DormitoryNotes\reports\s11-south-facade-0900.png" "S11"
