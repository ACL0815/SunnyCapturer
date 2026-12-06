#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$r3=Join-Path $root 'docs\diagnostics\2026-10-29-toolbar-r3'
$pm=Get-Content -LiteralPath (Join-Path $r3 'r2-final\patch-manifest.json') -Raw|ConvertFrom-Json -AsHashtable -DateKind String
$extra=@('docs/diagnostics/2026-10-29-toolbar-missing-r3.md','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/ANLEITUNG.md','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Test-TrayRestart.ps1','docs/diagnostics/2026-10-29-toolbar-r3/user-acceptance/Show-OverlaySession.ps1')
$paths=@($pm.files.path)+$extra
$stream=[IO.MemoryStream]::new()
$commands=[Collections.Generic.List[object]]::new()
function AppendGit([string[]]$Arguments,[int]$Expected){
    $si=[Diagnostics.ProcessStartInfo]::new('git')
    $si.WorkingDirectory=$root;$si.UseShellExecute=$false;$si.CreateNoWindow=$true;$si.RedirectStandardOutput=$true;$si.RedirectStandardError=$true
    $si.Environment['GIT_OPTIONAL_LOCKS']='0'
    foreach($a in $Arguments){$si.ArgumentList.Add($a)}
    $p=[Diagnostics.Process]::Start($si)
    $err=$p.StandardError.ReadToEndAsync()
    $p.StandardOutput.BaseStream.CopyTo($stream);$p.WaitForExit()
    $commands.Add([ordered]@{arguments=$Arguments;exit=$p.ExitCode;expected=$Expected;stderr=$err.GetAwaiter().GetResult()})
    if($p.ExitCode -ne $Expected){throw 'Commit patch generation failed.'}
}
try {
    AppendGit @('diff','--binary','--no-ext-diff','HEAD','--','src','tests') 0
    $untracked=@(git -C $root ls-files --others --exclude-standard -- src tests)
    foreach($p in $untracked){AppendGit @('diff','--no-index','--binary','--','/dev/null',$p) 1}
    foreach($p in $extra){
        $tracked=@(git -C $root ls-files -- $p)
        if($tracked.Count){AppendGit @('diff','--binary','--no-ext-diff','HEAD','--',$p) 0}
        else {AppendGit @('diff','--no-index','--binary','--','/dev/null',$p) 1}
    }
    $patch=Join-Path $PSScriptRoot 'final-commit.patch'
    [IO.File]::WriteAllBytes($patch,$stream.ToArray())
} finally {$stream.Dispose()}
$statLines=@(git -C $root apply --numstat $patch)
if($LASTEXITCODE -ne 0){throw 'Numstat failed.'}
$stats=@{}
foreach($line in $statLines){$parts=$line -split "`t";$stats[$parts[2]]=@([int]$parts[0],[int]$parts[1])}
$rows=@(foreach($p in $paths){
    $full=Join-Path $root $p;$i=Get-Item -LiteralPath $full
    if(-not $stats.ContainsKey($p)){throw "Commit file lacks stat, $p."}
    [ordered]@{path=$p;added=$stats[$p][0];removed=$stats[$p][1];lines=[IO.File]::ReadAllLines($full).Count;bytes=$i.Length;sha256=(Get-FileHash -LiteralPath $full).Hash}
})
$old=[IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'Kurzbericht.before.md'))
$current=[IO.File]::ReadAllBytes((Join-Path $root $extra[0]))
$prefix=$current.Length -gt $old.Length -and ([Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($old)) -ceq [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([byte[]]$current[0..($old.Length-1)])))
$addition=[Text.Encoding]::UTF8.GetString($current[$old.Length..($current.Length-1)])
$checks=[ordered]@{count22=($rows.Count -eq 22 -and $stats.Count -eq 22);allUnique=(@($rows.path|Select-Object -Unique).Count -eq 22);product18=($pm.files.Count -eq 18);onlyFinalParagraphAdded=($prefix -and [regex]::Matches($addition,'Abschließender Abnahmestatus').Count -eq 1 -and @($addition.Trim() -split '(\r?\n){2,}').Count -eq 1);requiredH1Hash=(@($rows|Where-Object path -like '*Show-OverlaySession.ps1')[0].sha256 -eq 'AEFE9370DBD1A371E47ABE69C6B6251185BD0DA807E058910DD84DE2D4B180F3')}
$binding=[ordered]@{utc=[datetime]::UtcNow.ToString('O');root=$root;branch=(& git -C $root branch --show-current);head=(& git -C $root rev-parse HEAD);files=$rows;added=($rows.added|Measure-Object -Sum).Sum;removed=($rows.removed|Measure-Object -Sum).Sum;productAdded=1383;productRemoved=57;patch=$patch;patchSha256=(Get-FileHash -LiteralPath $patch).Hash;checks=$checks;commands=$commands;excluded='All generated JSON, manifests, fixtures, logs, outputs, verifier files and final-commit.patch are excluded from the 22 intended commit paths.'}
$binding|ConvertTo-Json -Depth 12|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'commit-file-manifest.json') -Encoding utf8
$statLines|Set-Content -LiteralPath (Join-Path $PSScriptRoot 'commit-numstat.tsv') -Encoding utf8
git -C $root apply --stat $patch | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'commit-diffstat.txt') -Encoding utf8
git -C $root apply --reverse --check $patch
$reverseExit=$LASTEXITCODE
[ordered]@{checks=$checks;files=$rows.Count;added=$binding.added;removed=$binding.removed;patchSha256=$binding.patchSha256;reverseCheckExit=$reverseExit}|ConvertTo-Json -Depth 8|Tee-Object -FilePath (Join-Path $PSScriptRoot 'commit-binding-result.json')
if(@($checks.Values|Where-Object {-not $_}).Count -or $reverseExit -ne 0){exit 1}
