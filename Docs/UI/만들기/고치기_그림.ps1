# 목수의 판에 나오는 "바닥 고치기", "벽 고치기" 그림을 그린다. 넓히기 그림(UI_WidenIcon)과 같은 색과 굵기. 저장소 맨 위에서 실행한다.
param([string]$out = "Assets/_Project/Art/UI/Shop")
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path $out).Path
function C($hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Brush($hex) { New-Object System.Drawing.SolidBrush (C $hex) }
function Ink($w) { $p = New-Object System.Drawing.Pen (C '#1e1414'), $w; $p.LineJoin = 'Miter'; $p }
function Pts($a) { $r = @(); for ($i = 0; $i -lt $a.Count; $i += 2) { $r += New-Object System.Drawing.PointF $a[$i], $a[$i + 1] }; , [System.Drawing.PointF[]]$r }
function Shape($g, $hex, $w, $a) { $p = Pts $a; $g.FillPolygon((Brush $hex), $p); $g.DrawPolygon((Ink $w), $p) }
function Box($g, $hex, $w, $x, $y, $x2, $y2) { Shape $g $hex $w @($x, $y, $x2, $y, $x2, $y2, $x, $y2) }
function Canvas { $b = New-Object System.Drawing.Bitmap 512, 512; $g = [System.Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $b, $g }
function Hammer($g) {   # 오른쪽 아래에 기댄 망치
    $s = $g.Save(); $g.TranslateTransform(372, 330); $g.RotateTransform(35)
    Box $g '#eba93f' 7 -15 -40 15 130
    Box $g '#8f8a86' 7 -62 -92 62 -38
    $g.Restore($s)
}
# 바닥: 새 마루 네 줄, 가운데 한 장은 새로 끼우는 중
$b, $g = Canvas
Box $g '#b96c42' 6 76 116 436 396
for ($i = 0; $i -lt 4; $i++) { Box $g '#dfbe8d' 5 98 (138 + 64 * $i) 414 (202 + 64 * $i) }
foreach ($s in @(@(230, 0), @(320, 1), @(180, 2), @(290, 3))) { $g.DrawLine((Ink 5), $s[0], 138 + 64 * $s[1], $s[0], 202 + 64 * $s[1]) }
Shape $g '#f3d9a8' 6 @(120, 196, 306, 178, 312, 238, 126, 256)
foreach ($n in @(@(140, 224), @(292, 208))) { $g.FillEllipse((Brush '#1e1414'), $n[0] - 6, $n[1] - 6, 12, 12) }
Hammer $g
$b.Save("$out\UI_RepairFloorIcon.png"); $g.Dispose(); $b.Dispose()
# 벽: 회벽과 나무 기둥
$b, $g = Canvas
Box $g '#f0e2c0' 6 76 116 436 396
Shape $g '#b96c42' 5 @(110, 356, 238, 156, 270, 156, 142, 356)
Box $g '#b96c42' 6 76 116 436 160
Box $g '#b96c42' 6 76 352 436 396
foreach ($x in 76, 238, 396) { Box $g '#b96c42' 6 $x 116 ($x + 40) 396 }
Hammer $g
$b.Save("$out\UI_RepairWallIcon.png"); $g.Dispose(); $b.Dispose()
