# SandWitch 자동 검사 훅 (Claude가 C# 파일을 쓰거나 고친 직후 실행)
# 방금 쓴 내용만 검사해서 규칙 위반이 있으면 Claude에게 알려 준다 (exit 2 = Claude에게 전달).
# 규칙 출처: CLAUDE.md 4장 (이름 규칙, 수치는 Inspector/데이터에서)

[Console]::InputEncoding  = [Text.Encoding]::UTF8
[Console]::OutputEncoding = [Text.Encoding]::UTF8

$json = [Console]::In.ReadToEnd() | ConvertFrom-Json
$tool = $json.tool_name
$ti = $json.tool_input
$path = [string]$ti.file_path
if (-not $path.EndsWith('.cs')) { exit 0 }
# Input System이 자동 생성한 파일은 검사하지 않는다
if ($path -match '[\\/]_Project[\\/]Input[\\/]') { exit 0 }

# 방금 쓴 글만 모은다
$text = ''
if ($tool -eq 'Write') { $text = [string]$ti.content }
elseif ($tool -eq 'Edit') { $text = [string]$ti.new_string }
elseif ($tool -eq 'MultiEdit') { $text = ($ti.edits | ForEach-Object { $_.new_string }) -join "`n" }
if (-not $text) { exit 0 }

$problems = @()
$lines = $text -split "`n"
for ($i = 0; $i -lt $lines.Count; $i++) {
    $line = $lines[$i]
    $code = ($line -split '//')[0]   # 주석은 빼고 코드 부분만

    if ($code -cmatch 'SandWich') {
        $problems += "이름 규칙: 'SandWich' → 음식은 'Sandwich'로 쓴다. | $($line.Trim())"
    }
    if ($code -cmatch 'SandWitch') {
        $problems += "이름 규칙: 'SandWitch'는 모래마녀 캐릭터 이름. 음식이면 'Sandwich'로 바꾸고, 캐릭터 코드면 무시. | $($line.Trim())"
    }
    if ($code -match '\bconst\s+(int|float|double)\s+\w+\s*=\s*-?[\d.]+' -and $line -notmatch 'TODO\(임시\)') {
        $problems += "수치 규칙: 플레이 테스트로 바꿀 값이면 [SerializeField]나 데이터 에셋으로. 정말 고정값이면 무시. 임시값이면 // TODO(임시) 표시. | $($line.Trim())"
    }
}

if ($tool -eq 'Write' -and -not (Test-Path ($path -replace '\.cs$', '.cs.meta'))) {
    $problems += "새 스크립트: Docs/스테이지_코드_설명서.md에 이 스크립트 설명을 추가할 것."
}

if ($problems.Count -eq 0) { exit 0 }

[Console]::Error.WriteLine("[SandWitch 자동 검사] $([IO.Path]::GetFileName($path))")
$problems | ForEach-Object { [Console]::Error.WriteLine(" - $_") }
exit 2
