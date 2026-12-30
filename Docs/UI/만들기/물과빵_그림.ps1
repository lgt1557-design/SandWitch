# 물컵과 식빵 그림(Icon_WaterBread_Temp.png)을 그린다. 시안 물과빵_시안.html의 그림과 같은 모양이다. (저장소 맨 위에서 PowerShell로 실행)
Add-Type -AssemblyName System.Drawing
$k = 4; $bmp = New-Object Drawing.Bitmap (76 * $k), (64 * $k)
$g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($k, $k)
function Brush($hex) { New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex)) }
$ink = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#3d2814')), 3.5; $ink.LineJoin = 'Round'
function Loaf([single]$l, [single]$t, [single]$r, [single]$b, [single]$in) {
  $p = New-Object Drawing.Drawing2D.GraphicsPath; $m = ($l + $r) / 2
  $p.AddBezier($l + $in, $t + 18, $l - 5, $t + 5, $l + 9, $t - 1, $m, $t)
  $p.AddBezier($m, $t, $r - 9, $t - 1, $r + 5, $t + 5, $r - $in, $t + 18)
  $p.AddLine($r - $in, $b, $l + $in, $b); $p.CloseFigure(); $p }
$loaf = Loaf 5 9 47 56 3; $g.FillPath((Brush '#c98645'), $loaf); $g.DrawPath($ink, $loaf)
$g.FillPath((Brush '#f8dfa9'), (Loaf 11 15 41 50 3))
$cup = [Drawing.PointF[]]@((New-Object Drawing.PointF 48, 24), (New-Object Drawing.PointF 71, 24), (New-Object Drawing.PointF 68, 58), (New-Object Drawing.PointF 51, 58))
$water = [Drawing.PointF[]]@((New-Object Drawing.PointF 49, 34), (New-Object Drawing.PointF 70, 34), (New-Object Drawing.PointF 68, 57), (New-Object Drawing.PointF 51, 57))
$g.FillPolygon((Brush '#eefaff'), $cup); $g.FillPolygon((Brush '#7cc4e8'), $water); $g.DrawPolygon($ink, $cup)
$g.Dispose(); $bmp.Save((Join-Path (Get-Location) 'Assets/_Project/Art/UI/Icons/Icon_WaterBread_Temp.png'), [Drawing.Imaging.ImageFormat]::Png)
