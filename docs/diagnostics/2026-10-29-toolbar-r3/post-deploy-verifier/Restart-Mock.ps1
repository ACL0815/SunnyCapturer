#Requires -Version 7.5
param([ValidateSet('good','dll','settings-hash','diagnostics-off','duplicate','wrong-path','baseline')][string]$Case,[string]$Output)
$ErrorActionPreference='Stop'
$standard='C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\KairosCapture.exe'
$ticks=([datetime]'2026-10-29T12:14:37.6170047Z').Ticks+10000000
function Get-CimInstance {
    param($ClassName,$Filter)
    $path=if($Case -eq 'wrong-path'){'C:\fixture\KairosCapture.exe'}else{$standard}
    $row=[pscustomobject]@{ProcessId=$(if($Case -eq 'baseline'){26460}else{910099});ParentProcessId=1;ExecutablePath=$path;CreationDate=[datetime]::new($ticks-7,[DateTimeKind]::Utc);CommandLine='Synthetic verifier process query'}
    if($Case -eq 'duplicate'){@($row,$row)}else{$row}
}
function Get-Process { param($Id) [pscustomobject]@{Path=$standard;StartTime=[datetime]::new($ticks,[DateTimeKind]::Utc)} }
function Get-FileHash {
    param($LiteralPath)
    $hash=if($LiteralPath.EndsWith('KairosCapture.dll')){if($Case -eq 'dll'){'BAD'}else{'1A575E248EF77D060B22BE2B7E6B296A1BA2118734862A2AC15919141B18EABA'}}else{if($Case -eq 'settings-hash'){'BAD'}else{'66D71E58C392D08A6F109F4E2CC740DB14E7840DA2B3F3B1A06547070AAA4671'}}
    [pscustomobject]@{Hash=$hash}
}
function Get-Content {
    param($LiteralPath,[switch]$Raw)
    @{OverlayDiagnosticsEnabled=($Case -ne 'diagnostics-off');Hotkey='SyntheticFixture'} | ConvertTo-Json -Compress
}
$global:LASTEXITCODE=0
$text=& (Join-Path $PSScriptRoot '..\user-acceptance\Test-TrayRestart.ps1')
$exit=$LASTEXITCODE
$parsed=$text|ConvertFrom-Json -AsHashtable -DateKind String
$expected=if($Case -eq 'good'){0}else{2}
[ordered]@{source='Synthetic mocked process/hash/settings APIs only. Not a restart or P2.';case=$Case;helperExit=$exit;expectedExit=$expected;passed=($exit -eq $expected);helperOutput=$parsed}|ConvertTo-Json -Depth 20|Set-Content -LiteralPath $Output
if($exit -ne $expected){exit 1}
