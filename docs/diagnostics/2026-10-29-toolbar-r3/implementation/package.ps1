$ErrorActionPreference = 'Stop'
$taskCheckout = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
function Invoke-GitBytes([string[]]$Arguments, [int[]]$Expected = @(0)) {
    $taskInfo = [Diagnostics.ProcessStartInfo]::new('git')
    $taskInfo.WorkingDirectory = $taskCheckout
    $taskInfo.UseShellExecute = $false
    $taskInfo.CreateNoWindow = $true
    $taskInfo.RedirectStandardOutput = $true
    $taskInfo.RedirectStandardError = $true
    foreach ($taskArg in $Arguments) { $taskInfo.ArgumentList.Add($taskArg) }
    $taskProcess = [Diagnostics.Process]::Start($taskInfo)
    $taskBuffer = [IO.MemoryStream]::new()
    try {
        $taskProcess.StandardOutput.BaseStream.CopyTo($taskBuffer)
        $taskError = $taskProcess.StandardError.ReadToEnd()
        $taskProcess.WaitForExit()
        if ($taskProcess.ExitCode -notin $Expected) { throw "git failed $($taskProcess.ExitCode). $taskError" }
        return ,$taskBuffer.ToArray()
    }
    finally { $taskBuffer.Dispose(); $taskProcess.Dispose() }
}
$taskPatch = [IO.MemoryStream]::new()
try {
    $taskBytes = Invoke-GitBytes @('diff','--binary','--','src','tests')
    $taskPatch.Write($taskBytes)
    $taskAdded = [Text.Encoding]::UTF8.GetString((Invoke-GitBytes @('ls-files','--others','--exclude-standard','--','src','tests'))).Trim().Split("`n",[StringSplitOptions]::RemoveEmptyEntries)
    foreach ($taskName in $taskAdded) {
        $taskBytes = Invoke-GitBytes @('diff','--no-index','--binary','--','/dev/null',$taskName.Trim()) @(1)
        $taskPatch.Write($taskBytes)
    }
    $taskTarget = Join-Path $PSScriptRoot 'product.patch'
    [IO.File]::WriteAllBytes($taskTarget,$taskPatch.ToArray())
}
finally { $taskPatch.Dispose() }
$null = Invoke-GitBytes @('apply','--reverse','--check',$taskTarget)
$null = Invoke-GitBytes @('diff','--check')
$null = Invoke-GitBytes @('diff','--cached','--quiet')
[IO.File]::WriteAllBytes((Join-Path $PSScriptRoot 'diffstat.txt'),(Invoke-GitBytes @('apply','--stat',$taskTarget)))
$taskModified = [Text.Encoding]::UTF8.GetString((Invoke-GitBytes @('diff','--name-only','--','src','tests'))).Trim().Split("`n",[StringSplitOptions]::RemoveEmptyEntries)
$taskFiles = @($taskModified) + @($taskAdded)
[ordered]@{
    base=[Text.Encoding]::UTF8.GetString((Invoke-GitBytes @('rev-parse','HEAD'))).Trim()
    patchSha256=(Get-FileHash -LiteralPath $taskTarget).Hash
    patchBytes=(Get-Item -LiteralPath $taskTarget).Length
    files=@($taskFiles | Sort-Object | ForEach-Object { $taskName=$_.Trim(); [ordered]@{path=$taskName;sha256=(Get-FileHash -LiteralPath (Join-Path $taskCheckout $taskName)).Hash} })
    reverseApplyCheck=$true
    indexDiffEmpty=$true
} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PSScriptRoot 'patch-manifest.json')
$taskBaseline = Get-Content (Join-Path $PSScriptRoot 'red\baseline-run.json') -Raw | ConvertFrom-Json
$taskChecks = @($taskBaseline.sourceFilesBefore | ForEach-Object {
    $taskRelative = [IO.Path]::GetRelativePath($taskCheckout,$_.path)
    if ([IO.Path]::GetFileName($taskRelative) -notin @('OverlaySelfChecks.cs','ToolbarProbeRegressionChecks.cs')) {
        $taskOriginal = Invoke-GitBytes @('show',('HEAD:' + $taskRelative.Replace('\','/')))
        $taskRawHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($taskOriginal))
        $taskCrlf = [Text.Encoding]::UTF8.GetBytes([Text.Encoding]::UTF8.GetString($taskOriginal).Replace("`r`n","`n").Replace("`n","`r`n"))
        $taskCrlfHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($taskCrlf))
        [ordered]@{file=$taskRelative;redBuildInputSha256=$_.sha256;headRawSha256=$taskRawHash;headCrlfSha256=$taskCrlfHash;matchesHeadBaseline=$_.sha256 -in @($taskRawHash,$taskCrlfHash)}
    }
})
if (@($taskChecks | Where-Object {-not $_.matchesHeadBaseline}).Count) { throw 'RED product sources differ from HEAD, including checkout newline conversion.' }
[ordered]@{testOnlyChangesAtRedBuild=@('OverlaySelfChecks.cs','ToolbarProbeRegressionChecks.cs');checks=$taskChecks} | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $PSScriptRoot 'red-baseline-proof.json')
Get-Content (Join-Path $PSScriptRoot 'diffstat.txt')
Get-FileHash -LiteralPath $taskTarget
