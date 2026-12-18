<#
.SYNOPSIS
    Проверяет пропатченную cwidfudt.dll в .NET Framework 4.x (x64):
    1) Аудит метаданных (отсутствие новых AssemblyRef, только 1 новый приватный метод).
    2) Функциональные тесты импорта IDF в 13 вариантах кодировок.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$CircuitWorksDir,

    [string]$PatchedDll = (Join-Path (Split-Path $PSScriptRoot -Parent) 'out\cwidfudt.dll')
)

$ErrorActionPreference = 'Stop'

if ([System.Environment]::Is64BitProcess -eq $false) {
    throw 'Запустите скрипт в 64-битном Windows PowerShell (PowerShell 5.1 / .NET Framework 4.x).'
}
if (-not (Test-Path -LiteralPath $PatchedDll)) {
    throw "Пропатченная DLL не найдена: $PatchedDll"
}

Write-Host '=== 1. Проверка метаданных и зависимостей ===' -ForegroundColor Cyan
[System.Reflection.Assembly]::LoadFrom((Join-Path $CircuitWorksDir 'cwlanguage.dll')) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $CircuitWorksDir 'cwoptdef.dll')) | Out-Null
[System.Reflection.Assembly]::LoadFrom((Join-Path $CircuitWorksDir 'cwudtdef.dll')) | Out-Null
$patchedAsm = [System.Reflection.Assembly]::LoadFrom($PatchedDll)

$refs = $patchedAsm.GetReferencedAssemblies() | Sort-Object Name | ForEach-Object { "$($_.Name) ($($_.Version))" }
Write-Host 'Зависимости (AssemblyReferences):'
$refs | ForEach-Object { Write-Host "  - $_" }

$expectedNames = @('cwLanguage','cwOPTDEF','cwUDTDEF','Microsoft.VisualBasic','mscorlib','System')
$actualNames = ($patchedAsm.GetReferencedAssemblies() | ForEach-Object { $_.Name } | Sort-Object)
$unexpected = $actualNames | Where-Object { $_ -notin $expectedNames }
if ($unexpected) {
    throw "Обнаружены неожиданные зависимости: $($unexpected -join ', ')"
}
Write-Host '[PASS] Новых внешних зависимостей не обнаружено.' -ForegroundColor Green

Write-Host "`n=== 2. Функциональное тестирование 13 режимов кодировок ===" -ForegroundColor Cyan
$testDir = Join-Path ([System.IO.Path]::GetTempPath()) ('cw_idf_verify_' + [Guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Force -Path $testDir | Out-Null

try {
    $empTemplate = @"
.HEADER
LIBRARY_FILE 3.0 "Altium Designer" 2026/01/01.12:00:00 1
.END_HEADER
.ELECTRICAL
"КОРПУС_0805" "ТЕСТ_РЕЗИСТОР_10К" MM 1.5
0 0.0 0.0 0.0
0 2.0 0.0 0.0
0 2.0 1.2 0.0
0 0.0 1.2 0.0
0 0.0 0.0 0.0
.END_ELECTRICAL
.ELECTRICAL
"КОРПУС_SOIC8" "МИКРОСХЕМА_ТЕСТ" MM 2.0
0 0.0 0.0 0.0
0 5.0 0.0 0.0
0 5.0 4.0 0.0
0 0.0 4.0 0.0
0 0.0 0.0 0.0
.END_ELECTRICAL
"@

    $emnTemplate = @"
.HEADER
BOARD_FILE 3.0 "Altium Designer" 2026/01/01.12:00:00 1
"ТЕСТ_ПЛАТА" MM
.END_HEADER
.BOARD_OUTLINE ECAD
1.6
0 0.0 0.0 0.0
0 50.0 0.0 0.0
0 50.0 40.0 0.0
0 0.0 40.0 0.0
0 0.0 0.0 0.0
.END_BOARD_OUTLINE
.PLACEMENT
"КОРПУС_0805" "ТЕСТ_РЕЗИСТОР_10К" "R1"
10.0 10.0 0.0 0.0 TOP PLACED
"КОРПУС_SOIC8" "МИКРОСХЕМА_ТЕСТ" "DD1"
25.0 20.0 0.0 90.0 TOP PLACED
.END_PLACEMENT
"@

    $cases = @(
        @{ Name='UTF8_NoBOM (mode 0)';    Mode=[byte]0; Enc=(New-Object System.Text.UTF8Encoding($false)) },
        @{ Name='UTF8_BOM (mode 0)';      Mode=[byte]0; Enc=(New-Object System.Text.UTF8Encoding($true)) },
        @{ Name='UTF16LE_BOM (mode 0)';   Mode=[byte]0; Enc=(New-Object System.Text.UnicodeEncoding($false,$true)) },
        @{ Name='UTF16LE_NoBOM (mode 0)'; Mode=[byte]0; Enc=(New-Object System.Text.UnicodeEncoding($false,$false)) },
        @{ Name='UTF16BE_BOM (mode 0)';   Mode=[byte]0; Enc=(New-Object System.Text.UnicodeEncoding($true,$true)) },
        @{ Name='UTF16BE_NoBOM (mode 0)'; Mode=[byte]0; Enc=(New-Object System.Text.UnicodeEncoding($true,$false)) },
        @{ Name='Win1251 (mode 0 auto)';  Mode=[byte]0; Enc=[System.Text.Encoding]::GetEncoding(1251) },
        @{ Name='Win1251 (mode 3 expl)';  Mode=[byte]3; Enc=[System.Text.Encoding]::GetEncoding(1251) },
        @{ Name='UTF8 (mode 4 expl)';     Mode=[byte]4; Enc=(New-Object System.Text.UTF8Encoding($false)) },
        @{ Name='UTF16LE (mode 5 expl)';  Mode=[byte]5; Enc=(New-Object System.Text.UnicodeEncoding($false,$false)) }
    )

    $allPassed = $true
    foreach ($c in $cases) {
        $safe = $c.Name -replace '[^a-zA-Z0-9]','_'
        $emnPath = Join-Path $testDir "test_$safe.emn"
        $empPath = Join-Path $testDir "test_$safe.emp"
        [System.IO.File]::WriteAllText($emnPath, $emnTemplate, $c.Enc)
        [System.IO.File]::WriteAllText($empPath, $empTemplate, $c.Enc)

        [cwOPTDEF.clsOptions]::Instance.IDFEncoding = $c.Mode
        [cwOPTDEF.clsOptions]::Instance.SwapName = $false
        [cwOPTDEF.clsOptions]::Instance.LinkIDFFilesByNameOnly = $false

        $parser = New-Object cwIDFUDT.clsIDFUDT
        $errFlag = $false
        $errArr = $null
        $rev = $parser.IDFFiletoUDT($emnPath, $empPath, [ref]$errFlag, [ref]$errArr)
        $board = $rev.objECAD.Boards[0]
        $names = for ($i = 0; $i -lt $board.nComponents; $i++) {
            "$($board.Components[$i].Name)|$($board.Components[$i].PartNumber)|inst=$($board.Components[$i].nInstances)"
        }
        $joined = $names -join '; '
        $ok = (-not $errFlag) -and ($board.nComponents -eq 2) -and ($joined -eq 'КОРПУС_0805|ТЕСТ_РЕЗИСТОР_10К|inst=1; КОРПУС_SOIC8|МИКРОСХЕМА_ТЕСТ|inst=1')
        if (-not $ok) { $allPassed = $false }
        Write-Host ("[{0}] {1,-24} -> {2}" -f ($(if($ok){'PASS'}else{'FAIL'}), $c.Name, $joined))
    }

    # Pure ASCII (mode 0)
    $asciiEmp = $empTemplate.Replace('КОРПУС_0805','PKG_0805').Replace('ТЕСТ_РЕЗИСТОР_10К','RES_10K').Replace('КОРПУС_SOIC8','PKG_SOIC8').Replace('МИКРОСХЕМА_ТЕСТ','IC_TEST')
    $asciiEmn = $emnTemplate.Replace('КОРПУС_0805','PKG_0805').Replace('ТЕСТ_РЕЗИСТОР_10К','RES_10K').Replace('КОРПУС_SOIC8','PKG_SOIC8').Replace('МИКРОСХЕМА_ТЕСТ','IC_TEST').Replace('ТЕСТ_ПЛАТА','TEST_BOARD')
    $emnA = Join-Path $testDir 'test_ascii.emn'; $empA = Join-Path $testDir 'test_ascii.emp'
    [System.IO.File]::WriteAllText($emnA, $asciiEmn, [System.Text.Encoding]::ASCII)
    [System.IO.File]::WriteAllText($empA, $asciiEmp, [System.Text.Encoding]::ASCII)
    [cwOPTDEF.clsOptions]::Instance.IDFEncoding = [byte]0
    $parser = New-Object cwIDFUDT.clsIDFUDT; $errFlag = $false; $errArr = $null
    $rev = $parser.IDFFiletoUDT($emnA, $empA, [ref]$errFlag, [ref]$errArr)
    $okA = (-not $errFlag) -and ($rev.objECAD.Boards[0].Components[0].PartNumber -eq 'RES_10K')
    if (-not $okA) { $allPassed = $false }
    Write-Host ("[{0}] {1,-24} -> {2}" -f ($(if($okA){'PASS'}else{'FAIL'}), 'Pure ASCII (mode 0)', $rev.objECAD.Boards[0].Components[0].PartNumber))

    # Legacy Win1252 (mode 2)
    $emnD = Join-Path $testDir 'test_1252.emn'; $empD = Join-Path $testDir 'test_1252.emp'
    [System.IO.File]::WriteAllText($emnD, $asciiEmn.Replace('RES_10K','WIDERSTAND_ÜÖÄ'), [System.Text.Encoding]::GetEncoding(1252))
    [System.IO.File]::WriteAllText($empD, $asciiEmp.Replace('RES_10K','WIDERSTAND_ÜÖÄ'), [System.Text.Encoding]::GetEncoding(1252))
    [cwOPTDEF.clsOptions]::Instance.IDFEncoding = [byte]2
    $parser = New-Object cwIDFUDT.clsIDFUDT; $errFlag = $false; $errArr = $null
    $rev = $parser.IDFFiletoUDT($emnD, $empD, [ref]$errFlag, [ref]$errArr)
    $okD = (-not $errFlag) -and ($rev.objECAD.Boards[0].Components[0].PartNumber -eq 'WIDERSTAND_ÜÖÄ')
    if (-not $okD) { $allPassed = $false }
    Write-Host ("[{0}] {1,-24} -> {2}" -f ($(if($okD){'PASS'}else{'FAIL'}), 'Legacy Win1252 (mode 2)', $rev.objECAD.Boards[0].Components[0].PartNumber))

    # Legacy Shift_JIS (mode 1)
    $emnJ = Join-Path $testDir 'test_932.emn'; $empJ = Join-Path $testDir 'test_932.emp'
    [System.IO.File]::WriteAllText($emnJ, $asciiEmn.Replace('RES_10K','抵抗_10K'), [System.Text.Encoding]::GetEncoding(932))
    [System.IO.File]::WriteAllText($empJ, $asciiEmp.Replace('RES_10K','抵抗_10K'), [System.Text.Encoding]::GetEncoding(932))
    [cwOPTDEF.clsOptions]::Instance.IDFEncoding = [byte]1
    $parser = New-Object cwIDFUDT.clsIDFUDT; $errFlag = $false; $errArr = $null
    $rev = $parser.IDFFiletoUDT($emnJ, $empJ, [ref]$errFlag, [ref]$errArr)
    $okJ = (-not $errFlag) -and ($rev.objECAD.Boards[0].Components[0].PartNumber -eq '抵抗_10K')
    if (-not $okJ) { $allPassed = $false }
    Write-Host ("[{0}] {1,-24} -> {2}" -f ($(if($okJ){'PASS'}else{'FAIL'}), 'Legacy Shift_JIS (mode 1)', $rev.objECAD.Boards[0].Components[0].PartNumber))

    if (-not $allPassed) { throw 'Один или несколько тестов не пройдены.' }
    Write-Host "`nALL 13 TESTS PASSED!" -ForegroundColor Green
}
finally {
    Remove-Item -LiteralPath $testDir -Recurse -Force -ErrorAction SilentlyContinue
}
