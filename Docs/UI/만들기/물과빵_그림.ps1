# 작은 바게트와 물컵 그림(Icon_WaterBread_Temp.png)을 그린다. 바에 놓이는 물과 빵 모형과 같은 음식이다. 물컵의 모양은 시안 물과빵_시안.html에서 왔고, 식빵은 2026-12-31에 바게트로 바꿨다(사용자). (저장소 맨 위에서 PowerShell로 실행)
Add-Type -AssemblyName System.Drawing
$k = 4; $bmp = New-Object Drawing.Bitmap (76 * $k), (64 * $k)
$g = [Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($k, $k)
function Brush($hex) { New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml($hex)) }
$ink = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#3d2814')), 3.5; $ink.LineJoin = 'Round'
# 바게트: 가운데가 원점이고 옆으로 누운 모양을 비스듬히 세운다. 끝으로 갈수록 가늘다
$g.TranslateTransform(26.5, 31.5); $g.RotateTransform(-48); $g.ScaleTransform(0.92, 0.92)
$loaf = New-Object Drawing.Drawing2D.GraphicsPath
$loaf.AddBezier(-32, 0, -32, -15, -14, -13, 0, -13); $loaf.AddBezier(0, -13, 14, -13, 32, -15, 32, 0)
$loaf.AddBezier(32, 0, 32, 13, 14, 12, 0, 12); $loaf.AddBezier(0, 12, -14, 12, -32, 13, -32, 0); $loaf.CloseFigure()
$g.FillPath((Brush '#d9913f'), $loaf)
$cut = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#f8dfa9')), 5; $cut.StartCap = 'Round'; $cut.EndCap = 'Round'
foreach ($x in -17, -3, 11) { $g.DrawLine($cut, [single]$x, [single]4, [single]($x + 7), [single]-6) }   # 칼집
$g.DrawPath($ink, $loaf); $g.ResetTransform(); $g.ScaleTransform($k, $k)
$cup = [Drawing.PointF[]]@((New-Object Drawing.PointF 48, 27), (New-Object Drawing.PointF 72, 27), (New-Object Drawing.PointF 69, 60), (New-Object Drawing.PointF 51, 60))
$water = [Drawing.PointF[]]@((New-Object Drawing.PointF 49, 37), (New-Object Drawing.PointF 71, 37), (New-Object Drawing.PointF 69, 59), (New-Object Drawing.PointF 51, 59))
$g.FillPolygon((Brush '#eefaff'), $cup); $g.FillPolygon((Brush '#7cc4e8'), $water); $g.DrawPolygon($ink, $cup)
$g.Dispose(); $bmp.Save((Join-Path (Get-Location) 'Assets/_Project/Art/UI/Icons/Icon_WaterBread_Temp.png'), [Drawing.Imaging.ImageFormat]::Png)
