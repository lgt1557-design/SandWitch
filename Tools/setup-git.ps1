# SandWitch: 컴퓨터마다 한 번 실행하는 Git 설정
#   1) Git LFS 켜기   2) Unity 씬·프리팹 병합 도구(UnityYAMLMerge) 등록
# 실행: 프로젝트 폴더에서  powershell -ExecutionPolicy Bypass -File Tools\setup-git.ps1

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

git lfs install --local
Write-Host "[1/2] Git LFS 켜짐"

# ProjectVersion.txt에 적힌 Unity 버전의 UnityYAMLMerge를 찾는다.
$version = (Select-String -Path 'ProjectSettings\ProjectVersion.txt' -Pattern 'm_EditorVersion: (.+)').Matches[0].Groups[1].Value.Trim()
$merge = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\Tools\UnityYAMLMerge.exe"
if (-not (Test-Path $merge)) {
    Write-Warning "UnityYAMLMerge를 찾지 못함: $merge  (Unity $version 설치 경로 확인 필요)"
    exit 1
}
$mergePath = $merge -replace '\\', '/'

git config --local merge.unityyamlmerge.name "Unity SmartMerge"
# PowerShell 5.1은 따옴표를 그대로 넘기지 않아서 \" 로 감싼다 (경로에 공백이 있음)
git config --local merge.unityyamlmerge.driver ('\"' + $mergePath + '\" merge -p %O %B %A %A')
git config --local merge.unityyamlmerge.recursive binary
Write-Host "[2/2] UnityYAMLMerge 등록: $mergePath"
