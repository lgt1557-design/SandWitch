# png를 jpg로 줄여 옮긴다: 이야기_jpg.ps1 결과폴더 이름=그림.png ...
Add-Type -AssemblyName System.Drawing; $to = $args[0]; New-Item -ItemType Directory -Force $to | Out-Null
$c = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | ? { $_.MimeType -eq 'image/jpeg' }; $p = New-Object System.Drawing.Imaging.EncoderParameters 1; $p.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]90)
foreach ($a in $args[1..99]) { $n, $f = $a -split '=', 2; $i = [System.Drawing.Image]::FromFile($f); $i.Save((Join-Path (Resolve-Path $to) "$n.jpg"), $c, $p); $i.Dispose() }
