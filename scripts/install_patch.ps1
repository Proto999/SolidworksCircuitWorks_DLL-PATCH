<#
.SYNOPSIS
    Создаёт резервную копию оригинальной cwidfudt.dll и устанавливает пропатченную версию.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$CircuitWorksDir,

    [string]$PatchedDll = (Join-Path (Split-Path $PSScriptRoot -Parent) 'out\cwidfudt.dll')
)

$ErrorActionPreference = 'Stop'

if (Get-Process -Name SLDWORKS,CircuitWorks -ErrorAction SilentlyContinue) {
    throw 'Закройте SOLIDWORKS и CircuitWorks перед установкой патча.'
}

$targetDll = Join-Path $CircuitWorksDir 'cwidfudt.dll'
if (-not (Test-Path -LiteralPath $targetDll)) {
    throw "Целевой файл не найден: $targetDll"
}
if (-not (Test-Path -LiteralPath $PatchedDll)) {
    throw "Пропатченный файл не найден: $PatchedDll. Сначала выполните scripts\build_and_patch.ps1."
}

$backupDir = Join-Path $CircuitWorksDir '_backup_cyrillic_patch'
New-Item -ItemType Directory -Force -Path $backupDir | Out-Null

$backupOrig = Join-Path $backupDir 'cwidfudt.dll.orig'
if (-not (Test-Path -LiteralPath $backupOrig)) {
    Copy-Item -LiteralPath $targetDll -Destination $backupOrig
    Write-Host "Создана резервная копия оригинала: $backupOrig" -ForegroundColor Cyan
} else {
    Write-Host "Резервная копия оригинала уже существует (не перезаписана): $backupOrig" -ForegroundColor Yellow
}

Copy-Item -LiteralPath $PatchedDll -Destination $targetDll -Force
Write-Host 'Патч cwidfudt.dll успешно установлен.' -ForegroundColor Green
Get-FileHash -LiteralPath $backupOrig, $targetDll -Algorithm SHA256 | Format-Table -AutoSize
