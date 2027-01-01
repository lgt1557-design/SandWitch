# SandWitch: 컴퓨터마다 한 번 실행하는 Git 설정
#   1) Git LFS 켜기   2) 예전에 등록한 UnityYAMLMerge 빼기 (에러 창을 띄워서 쓰지 않음)
# 실행: 프로젝트 폴더에서  powershell -ExecutionPolicy Bypass -File Tools\setup-git.ps1

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

git lfs install --local
Write-Host "[1/2] Git LFS 켜짐"

$old = git config --local --get merge.unityyamlmerge.driver
if ($old) { git config --local --remove-section merge.unityyamlmerge }
Write-Host "[2/2] 씬은 Git의 보통 병합을 씀"
