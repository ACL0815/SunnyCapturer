#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$r3=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3'
function Read($p){Get-Content -LiteralPath $p -Raw|ConvertFrom-Json -AsHashtable -DateKind String}
$before=Read (Join-Path $PSScriptRoot 'before-identity.json')
$post=Read (Join-Path $r3 'post-deploy-verifier\after-identity.json')
$original=Read (Join-Path $r3 'post-deploy-verifier\suite-run.json')
$actualPath=Join-Path $original.artifact 'self-test\self-test.json'
$actual=Read $actualPath
$helper=Join-Path $r3 'user-acceptance\Show-OverlaySession.ps1'
$guide=Get-Content -LiteralPath (Join-Path $r3 'user-acceptance\ANLEITUNG.md') -Raw
$syntax=@(foreach($name in @('Show-OverlaySession.ps1','Test-TrayRestart.ps1')){
    $p=Join-Path $r3 ('user-acceptance\'+$name)
    $tokens=$null;$errors=$null
    $ast=[Management.Automation.Language.Parser]::ParseFile($p,[ref]$tokens,[ref]$errors)
    [ordered]@{name=$name;errors=@($errors|ForEach-Object Message);ordinaryComments=@($tokens|Where-Object {$_.Kind -eq 'Comment' -and $_.Text -notlike '#Requires*'}).Count;sha256=(Get-FileHash -LiteralPath $p).Hash}
})
$guideChecks=[ordered]@{steps=[regex]::Matches($guide,'(?m)^\d+\. ').Count;oneLiners=[regex]::Matches($guide,"(?m)^   & '[^']+\.ps1'").Count;f12OpenThenFinish=($guide -match '(?s)Lasse das echte Overlay geöffnet\..*Ctrl\+Shift\+F12 genau einmal.*Beende danach die Aufnahme');unavailableDocumented=$guide.Contains('unavailableProbes')}
$changedSincePost=@(foreach($f in $before.commitFiles){$old=@($post.commitFiles|Where-Object {$_.path -eq $f.path})[0];if($old.sha256 -ne $f.sha256){$f.path}})
$expectedChanged=@('docs\diagnostics\2026-10-29-toolbar-r3\user-acceptance\ANLEITUNG.md','docs\diagnostics\2026-10-29-toolbar-r3\user-acceptance\Show-OverlaySession.ps1')
$checks=[ordered]@{
    headAndBranch=($before.head -eq 'd68d01b4f4de5e5a2f76e8cbd0171350c58927d5' -and $before.branch -eq 'dev')
    h1HelperHash=((Get-FileHash -LiteralPath $helper).Hash -eq 'AEFE9370DBD1A371E47ABE69C6B6251185BD0DA807E058910DD84DE2D4B180F3')
    onlyExpectedTwoCommitFilesChangedSincePost=(($changedSincePost|Sort-Object|ConvertTo-Json -Compress) -ceq ($expectedChanged|Sort-Object|ConvertTo-Json -Compress))
    copiedSuiteUnchanged=((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'Test-Helpers.ps1')).Hash -eq (Get-FileHash -LiteralPath (Join-Path $r3 'post-deploy-verifier\Test-Helpers.ps1')).Hash)
    guide=($guideChecks.steps -eq 6 -and $guideChecks.oneLiners -eq 2 -and $guideChecks.f12OpenThenFinish -and $guideChecks.unavailableDocumented)
    syntax=(@($syntax|Where-Object {$_.errors.Count -or $_.ordinaryComments}).Count -eq 0)
    onePhysicalRead=([regex]::Matches((Get-Content -LiteralPath $helper -Raw),'\[IO\.File\]::ReadAllBytes\(').Count -eq 1)
    originalSuites=($original.exit -eq 0 -and $original.exe -eq (Join-Path $root 'artifacts\KairosCapture-win-x64\KairosCapture.exe') -and $original.exeSha256 -eq (Get-FileHash -LiteralPath $original.exe).Hash -and $original.dllSha256 -eq (Get-FileHash -LiteralPath (Join-Path (Split-Path -Parent $original.exe) 'KairosCapture.dll')).Hash -and $actual.passed -and $actual.exitCode -eq 0 -and $actual.checks.Count -eq 11 -and @($actual.checks|Where-Object status -ne 'passed').Count -eq 0 -and ($actual|ConvertTo-Json -Depth 15 -Compress) -ceq ($original.result|ConvertTo-Json -Depth 15 -Compress))
}
$gitChecks=[Collections.Generic.List[object]]::new()
foreach($args in @(@('apply','--reverse','--check','docs/diagnostics/2026-10-29-toolbar-r3/r2-final/full-product.patch'),@('diff','--check','HEAD','--','src','tests','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance'))){
    $text=& git @args 2>&1
    $exit=$LASTEXITCODE
    $gitChecks.Add([ordered]@{command='git '+($args -join ' ');exit=$exit;output=@($text|ForEach-Object ToString)})
    if($exit -ne 0){throw 'Git check failed.'}
}
$checks['gitChecks']=(@($gitChecks|Where-Object exit -ne 0).Count -eq 0)
$reading=@('acceptance-scope-v2.md','r2-final\full-product.patch','post-deploy-verifier\REPORT.md','post-deploy-verifier\verification-matrix.md','post-deploy-verifier\FINDING-H1.md','post-deploy-verifier\ProducerFixture\Program.cs','h1-fix\REPORT.md','h1-fix\fix-only.patch','h1-fix\Test-H1Boundaries.ps1','comments-h1.md','review-sol-r4-h1.md','review-opus-r4-h1.md','review-decision-r4-h1.md','user-acceptance\ANLEITUNG.md','user-acceptance\Test-TrayRestart.ps1','user-acceptance\Show-OverlaySession.ps1')
$readManifest=@($reading|ForEach-Object {$p=Join-Path $r3 $_;[ordered]@{path=$p;bytes=(Get-Item -LiteralPath $p).Length;sha256=(Get-FileHash -LiteralPath $p).Hash}})
[ordered]@{checks=$checks;syntax=$syntax;guide=$guideChecks;changedSincePost=$changedSincePost;gitChecks=$gitChecks;originalSuitePath=$actualPath;originalSuiteSha256=(Get-FileHash -LiteralPath $actualPath).Hash;originalCommandReceipt=(Join-Path $r3 'post-deploy-verifier\suite-run.json');originalSuite=$actual;reuse='Historical direct Standard-Apphost run, reused only after exact source54 and release12 binding. No product suite rerun for the PS1-only fix.';filesRead=$readManifest;fullPatchReadRanges=@('1-300','301-600','601-900','901-1200','1201-1500','1501-1780','1781-1997');actualPatchRegenerated=$true} | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'contract-audit.json') -Encoding utf8
$checks|ConvertTo-Json
if(@($checks.Values|Where-Object {-not $_}).Count){exit 1}
