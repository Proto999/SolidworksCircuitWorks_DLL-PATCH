<#
.SYNOPSIS
    Восстанавливает оригинальную cwidfudt.dll из резервной копии.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$CircuitWorksDir
)

$ErrorActionPreference = 'Stop'

if (Get-Process -Name SLDWORKS,CircuitWorks -ErrorAction SilentlyContinue) {
    throw 'Закройте SOLIDWORKS и CircuitWorks перед откатом патча.'
}

$targetDll = Join-Path $CircuitWorksDir 'cwidfudt.dll'
$backupOrig = Join-Path $CircuitWorksDir '_backup_cyrillic_patch\cwidfudt.dll.orig'
if (-not (Test-Path -LiteralPath $backupOrig)) {
    throw "Резервная копия оригинала не найдена: $backupOrig"
}

Copy-Item -LiteralPath $backupOrig -Destination $targetDll -Force
Write-Host 'Оригинальный cwidfudt.dll успешно восстановлен.' -ForegroundColor Green
Get-FileHash -LiteralPath $backupOrig, $targetDll -Algorithm SHA256 | Format-Table -AutoSize
