#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$r3=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3'
$identity=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'before-identity.json') -Raw|ConvertFrom-Json -AsHashtable -DateKind String
$num=@{}
Get-Content -LiteralPath (Join-Path $PSScriptRoot 'product-numstat.tsv')|ForEach-Object {$parts=$_ -split "`t";$num[$parts[2]]=@([int]$parts[0],[int]$parts[1])}
$rows=@(foreach($file in $identity.commitFiles){
    $path=$file.path.Replace('\','/')
    $stat=if($num.ContainsKey($path)){$num[$path]}else{@(@([IO.File]::ReadAllLines((Join-Path $root $path))).Count,0)}
    [ordered]@{path=$path;added=$stat[0];removed=$stat[1];bytes=$file.bytes;sha256=$file.sha256;scope= $(if($path -like 'src/*' -or $path -like 'tests/*'){'Product'}else{'Documentation or acceptance helper'})}
})
$rows|ConvertTo-Json -Depth 6|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'commit-file-manifest.json') -Encoding utf8
$syntax=@(foreach($name in @('Test-TrayRestart.ps1','Show-OverlaySession.ps1')){
    $path=Join-Path $r3 ('user-acceptance\'+$name)
    $tokens=$null;$errors=$null
    $null=[Management.Automation.Language.Parser]::ParseFile($path,[ref]$tokens,[ref]$errors)
    [ordered]@{name=$name;errors=@($errors|ForEach-Object Message);nonDirectiveComments=@($tokens|Where-Object {$_.Kind -eq 'Comment' -and $_.Text -notlike '#Requires*'}).Count;sha256=(Get-FileHash -LiteralPath $path).Hash}
})
$guide=Get-Content -LiteralPath (Join-Path $r3 'user-acceptance\ANLEITUNG.md') -Raw
$guideChecks=[ordered]@{numberedSteps=[regex]::Matches($guide,'(?m)^\d+\. ').Count;oneLiners=[regex]::Matches($guide,"(?m)^   & '[^']+\.ps1'").Count;f12OpenThenFinish=($guide -match '(?s)Lasse das echte Overlay geöffnet\..*Ctrl\+Shift\+F12 genau einmal.*Beende danach die Aufnahme');sameP1=($guide.Contains('26460') -and $guide.Contains('2026-10-29T12:14:37.6170047Z'))}
$reading=@('acceptance-scope-v2.md','r2-final\full-product.patch','review-decision-r3.md','review-sol-r3.md','review-opus-r3.md','comments-acceptance.md','final-verifier\REPORT.md','final-verifier\verification-matrix.md','shell-deploy\REPORT.md','shell-deploy\Deploy.ps1','shell-deploy\Common.ps1','shell-deploy\NativeWindows.cs','shell-deploy\Audit-WindowGuards.ps1','shell-deploy\PostDeployment.ps1','shell-deploy\Test-AcceptanceHelpers.ps1','user-acceptance\ANLEITUNG.md','user-acceptance\Test-TrayRestart.ps1','user-acceptance\Show-OverlaySession.ps1')
$readManifest=@($reading|ForEach-Object {$p=Join-Path $r3 $_;[ordered]@{path=$p;sha256=(Get-FileHash -LiteralPath $p).Hash;bytes=(Get-Item -LiteralPath $p).Length}})
[ordered]@{files=$readManifest;diffReadLineRanges=@(@(1,500),@(501,1000),@(1001,1500),@(1501,1997));totalDiffLines=1997;allDiffLinesRead=$true;additionalFullRead=(Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-missing-r3.md')}|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'read-coverage.json')
$result=[ordered]@{commitFiles=$rows.Count;added=($rows.added|Measure-Object -Sum).Sum;removed=($rows.removed|Measure-Object -Sum).Sum;productAdded=1383;productRemoved=57;guide=$guideChecks;syntax=$syntax;generatedOutputsExcluded=$true}
$result|ConvertTo-Json -Depth 10|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'commit-scope-checks.json')
$result|ConvertTo-Json -Depth 10
if($rows.Count -ne 22 -or $guideChecks.numberedSteps -ne 6 -or $guideChecks.oneLiners -ne 2 -or -not $guideChecks.f12OpenThenFinish -or @($syntax|Where-Object {$_.errors.Count -or $_.nonDirectiveComments}).Count){exit 1}
