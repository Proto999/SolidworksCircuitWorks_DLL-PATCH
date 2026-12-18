<#
.SYNOPSIS
    Собирает IdfEncodingHelper.dll из исходников и патчит локальную копию cwidfudt.dll.
    Оригинальный файл SOLIDWORKS не изменяется.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$CircuitWorksDir,

    [string]$OutDir = (Join-Path (Split-Path $PSScriptRoot -Parent) 'out')
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path $PSScriptRoot -Parent
$origDll = Join-Path $CircuitWorksDir 'cwidfudt.dll'
if (-not (Test-Path -LiteralPath $origDll)) {
    throw "Файл cwidfudt.dll не найден по пути: $origDll"
}

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "Не найден компилятор .NET Framework 4.x: $csc"
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$origCopy = Join-Path $OutDir 'cwidfudt.dll.orig'
$helperDll = Join-Path $OutDir 'IdfEncodingHelper.dll'
$patchedDll = Join-Path $OutDir 'cwidfudt.dll'

Copy-Item -LiteralPath $origDll -Destination $origCopy -Force

Write-Host '[1/3] Компиляция src\IdfEncodingHelper.cs (.NET Framework 4.x x64)...' -ForegroundColor Cyan
& $csc /nologo /target:library /platform:x64 /optimize+ "/out:$helperDll" (Join-Path $repoRoot 'src\IdfEncodingHelper.cs')
if ($LASTEXITCODE -ne 0) { throw "Ошибка компиляции IdfEncodingHelper.cs (код $LASTEXITCODE)" }

Write-Host '[2/3] Применение IL-патча через src\Patcher...' -ForegroundColor Cyan
dotnet run --project (Join-Path $repoRoot 'src\Patcher\Patcher.csproj') --configuration Release -- `
    --input $origCopy `
    --helper $helperDll `
    --output $patchedDll `
    --refs-dir $CircuitWorksDir
if ($LASTEXITCODE -ne 0) { throw "Ошибка патчера (код $LASTEXITCODE)" }

Write-Host '[3/3] Контрольные суммы SHA-256:' -ForegroundColor Cyan
Get-FileHash -LiteralPath $origCopy, $patchedDll -Algorithm SHA256 | Format-Table -AutoSize
Write-Host "Готово. Пропатченный файл: $patchedDll" -ForegroundColor Green
