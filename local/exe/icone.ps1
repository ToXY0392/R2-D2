# Génère R2.ico (256/48/32/16 px) : la silhouette de R2 du menu, jaune sur fond sombre arrondi.
Add-Type -AssemblyName System.Drawing
$ico = Join-Path $PSScriptRoot 'R2.ico'

function New-R2Png([int]$n) {
  $bmp = New-Object System.Drawing.Bitmap $n, $n
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.SmoothingMode = 'AntiAlias'
  $g.Clear([System.Drawing.Color]::Transparent)
  # Fond : carré arrondi sombre, liseré bleu holo
  $r = [single]($n * 0.22); $m = [single]($n * 0.02); $w = [single]($n - 2 * $m)
  $bg = New-Object System.Drawing.Drawing2D.GraphicsPath
  $bg.AddArc($m, $m, $r, $r, 180, 90); $bg.AddArc($m + $w - $r, $m, $r, $r, 270, 90)
  $bg.AddArc($m + $w - $r, $m + $w - $r, $r, $r, 0, 90); $bg.AddArc($m, $m + $w - $r, $r, $r, 90, 90); $bg.CloseFigure()
  $g.FillPath((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 5, 8, 18))), $bg)
  $g.DrawPath((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(140, 111, 216, 255)), ([single]([math]::Max(1, $n * 0.02)))), $bg)
  # Dessin 24x24 du menu, mis à l'échelle (marge 2 unités)
  $k = [single]($n / 26.0); $o = [single](1.0 * $k)
  $g.TranslateTransform($o, $o); $g.ScaleTransform($k, $k)
  $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 255, 224, 102)), ([single]$(if ($n -ge 48) { 1.4 } else { 2.0 }))
  $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
  $g.DrawArc($pen, 7, 4.5, 10, 10, 180, 180)          # dôme
  $g.DrawLine($pen, 7, 9.5, 17, 9.5)
  $g.DrawEllipse($pen, 10.9, 5.5, 2.2, 2.2)           # œil
  $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 7.5, 9.5), (New-Object System.Drawing.PointF 7.5, 19), (New-Object System.Drawing.PointF 16.5, 19), (New-Object System.Drawing.PointF 16.5, 9.5)))
  foreach ($l in @(@(10, 12.5, 14, 12.5), @(10, 15.5, 11.5, 15.5), @(4.5, 10.5, 7.5, 10.5), @(16.5, 10.5, 19.5, 10.5), @(5.5, 10.5, 5.5, 19.5), @(18.5, 10.5, 18.5, 19.5), @(4, 19.5, 7, 19.5), @(17, 19.5, 20, 19.5))) {
    $g.DrawLine($pen, [single]$l[0], [single]$l[1], [single]$l[2], [single]$l[3])
  }
  $g.DrawLines($pen, [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF 10.5, 19), (New-Object System.Drawing.PointF 10.5, 20.5), (New-Object System.Drawing.PointF 13.5, 20.5), (New-Object System.Drawing.PointF 13.5, 19)))
  $g.Dispose()
  $ms = New-Object System.IO.MemoryStream
  $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
  if ($n -eq 256) { [IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'R2-apercu.png'), $ms.ToArray()) }
  return , $ms.ToArray()
}

$sizes = 256, 48, 32, 16
$pngs = foreach ($s in $sizes) { , (New-R2Png $s) }
$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $out
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]$sizes.Count)
$off = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
  $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
  $bw.Write([byte]$b); $bw.Write([byte]$b); $bw.Write([byte]0); $bw.Write([byte]0)
  $bw.Write([uint16]1); $bw.Write([uint16]32); $bw.Write([uint32]$pngs[$i].Length); $bw.Write([uint32]$off)
  $off += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush(); [IO.File]::WriteAllBytes($ico, $out.ToArray())
"R2.ico écrit"
