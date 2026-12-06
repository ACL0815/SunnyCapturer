#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
function Read($Name){Get-Content -LiteralPath (Join-Path $PSScriptRoot $Name) -Raw|ConvertFrom-Json -AsHashtable -DateKind String}
$bound=Read 'commit-file-manifest.json'
$files=@(foreach($f in $bound.files){
    $p=Join-Path $root $f.path
    [ordered]@{path=$f.path;bytes=(Get-Item -LiteralPath $p).Length;sha256=(Get-FileHash -LiteralPath $p).Hash;passed=((Get-Item -LiteralPath $p).Length -eq $f.bytes -and (Get-FileHash -LiteralPath $p).Hash -eq $f.sha256)}
})
$contract=Read 'contract-audit.json';$audit=Read 'independent-evidence-audit.json'
$unchanged=Read 'unchanged.json';$before=Read 'before-identity.json'
$checks121=@(Read 'helper-independent-results-v2.json')
$independent=Read 'independent-results.json'
$red=Read 'red-producer-repro.json';$redCommand=Read 'red-confirmed-command.json'
$green=Read 'partial-producer-repro.json';$commands=@(Read 'command-results.json');$guards=@(Read 'live-guard-results.json')
$processes=@(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'"|ForEach-Object {
    $p=Get-Process -Id $_.ProcessId
    [ordered]@{pid=$p.Id;path=$p.Path;nativeCreationTicks=$p.StartTime.ToUniversalTime().Ticks;nativeCreationUtc=$p.StartTime.ToUniversalTime().ToString('O')}
})
$links=@(foreach($name in @('REPORT.md','verification-matrix.md')){
    $text=Get-Content -LiteralPath (Join-Path $PSScriptRoot $name) -Raw
    foreach($m in [regex]::Matches($text,'\]\(([^)]+)\)')){
        $p=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot $m.Groups[1].Value))
        [ordered]@{document=$name;link=$m.Groups[1].Value;resolved=$p;exists=(Test-Path -LiteralPath $p)}
    }
})
$matrix=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'verification-matrix.md') -Raw
$checks=[ordered]@{
    commit22StillBound=($files.Count -eq 22 -and @($files|Where-Object {-not $_.passed}).Count -eq 0)
    completePatchStillBound=((Get-FileHash -LiteralPath $bound.patch).Hash -eq $bound.patchSha256)
    bindingChecksAllGreen=(@($bound.checks.Values|Where-Object {-not $_}).Count -eq 0)
    identityAfterAllGreen=(@((Read 'after-checks.json').Values|Where-Object {-not $_}).Count -eq 0)
    protectedStateUnchanged=(@($unchanged.Values|Where-Object {-not $_}).Count -eq 0)
    contractGreen=(@($contract.checks.Values|Where-Object {-not $_}).Count -eq 0)
    evidenceAuditGreen=(@($audit.checks.Values|Where-Object {-not $_}).Count -eq 0)
    independentSuite121=($checks121.Count -eq 121 -and @($checks121|Where-Object {-not $_.pass}).Count -eq 0)
    ownChecks79AndCases34=($independent.checks.Count -eq 79 -and $independent.results.Count -eq 34 -and @($independent.checks|Where-Object {-not $_.passed}).Count -eq 0 -and @($independent.results|Where-Object source -eq 'ActualDeployedOffscreenProducer').Count -eq 5)
    genuineRed=($redCommand.exit -eq 1 -and $red[0].actualEvidenceCheck -and -not $red[1].actualEvidenceCheck -and $red[1].output.problems.Count -eq 2 -and (Get-Item -LiteralPath (Join-Path $PSScriptRoot 'h1-red-confirmed.stderr.txt')).Length -eq 0)
    greenSameRawLines=($green.Count -eq 2 -and @($green|Where-Object {-not $_.actualEvidenceCheck}).Count -eq 0 -and $green[1].storedLineSha256 -eq $red[1].storedLineSha256)
    actualProducerPassed=(@($commands|Where-Object {$_.name -in @('producer-build','producer-run') -and $_.exit -eq 0}).Count -eq 2)
    liveGuardsReject=($guards.Count -eq 4 -and @($guards|Where-Object exit -ne 2).Count -eq 0)
    exactlyTwoPendingGroups=([regex]::Matches($matrix,'(?m)^\| Nutzerabnahmegruppe [12]\. .*\*\*pending user acceptance\*\*').Count -eq 2 -and [regex]::Matches($matrix,'(?m)^\| Nutzerabnahmegruppe ').Count -eq 2)
    normalProcessStillSame=($processes.Count -eq 1 -and $processes[0].pid -eq $before.processes[0].pid -and $processes[0].nativeCreationTicks -eq $before.processes[0].nativeCreationTicks -and $processes[0].path -ieq $before.processes[0].path)
    indexStillSame=((Get-FileHash -LiteralPath (Join-Path $root '.git\index')).Hash -eq $before.indexSha256)
    headStillSame=((& git -C $root rev-parse HEAD) -eq $before.head)
    allLinksExist=(@($links|Where-Object {-not $_.exists}).Count -eq 0)
}
[ordered]@{utc=[datetime]::UtcNow.ToString('O');checks=$checks;files=$files;normalProcesses=$processes;links=$links;provider='codex';model='gpt-6.1-sol';reasoningEffort='xhigh';overall=$(if(@($checks.Values|Where-Object {-not $_}).Count){'FAIL'}else{'PASS technical user scope v2'});pendingUserAcceptanceGroups=2;noCommitPerformed=$true;manifestSha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot 'commit-file-manifest.json')).Hash}|ConvertTo-Json -Depth 15|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'final-checks.json') -Encoding utf8
$checks|ConvertTo-Json
if(@($checks.Values|Where-Object {-not $_}).Count){exit 1}
