$ErrorActionPreference = 'Stop'
$taskRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$taskStream = [IO.MemoryStream]::new()
$taskCommands = [Collections.Generic.List[object]]::new()
function Append-Git([string[]]$Arguments, [int]$Expected) {
    $taskInfo = [Diagnostics.ProcessStartInfo]::new('git')
    $taskInfo.WorkingDirectory=$taskRoot; $taskInfo.UseShellExecute=$false; $taskInfo.CreateNoWindow=$true
    $taskInfo.RedirectStandardOutput=$true; $taskInfo.RedirectStandardError=$true
    $taskInfo.Environment['GIT_OPTIONAL_LOCKS']='0'
    foreach ($taskArg in $Arguments) { $taskInfo.ArgumentList.Add($taskArg) }
    $taskProcess = [Diagnostics.Process]::Start($taskInfo)
    try {
        $taskError=$taskProcess.StandardError.ReadToEndAsync()
        $taskProcess.StandardOutput.BaseStream.CopyTo($taskStream)
        $taskProcess.WaitForExit()
        $taskCommands.Add([ordered]@{executable='git';arguments=$Arguments;exitCode=$taskProcess.ExitCode;expected=$Expected;stderr=$taskError.GetAwaiter().GetResult()})
        if ($taskProcess.ExitCode -ne $Expected) { throw 'Unexpected git diff exit.' }
    } finally { $taskProcess.Dispose() }
}
try {
    Append-Git @('diff','--binary','--no-ext-diff','HEAD','--','src','tests') 0
    $taskUntracked = @(git -C $taskRoot ls-files --others --exclude-standard -- src tests)
    foreach ($taskPath in $taskUntracked) { Append-Git @('diff','--no-index','--binary','--','/dev/null',$taskPath) 1 }
    $taskPath=Join-Path $PSScriptRoot 'regenerated-product.patch'
    [IO.File]::WriteAllBytes($taskPath,$taskStream.ToArray())
    $taskHash=(Get-FileHash -LiteralPath $taskPath).Hash
    $taskExpectedHash='5B31193449D11816315B1C8A144036B9A020ACA66EC553B91A82712FB66C058B'
    [ordered]@{sha256=$taskHash;expected=$taskExpectedHash;matches=($taskHash -eq $taskExpectedHash);bytes=(Get-Item -LiteralPath $taskPath).Length;untracked=$taskUntracked;commands=$taskCommands} |
        ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'regenerated-patch.json')
    if ($taskHash -ne $taskExpectedHash) { throw 'Regenerated patch differs.' }
    Write-Output "PASS exact regenerated full patch $taskHash"
} finally { $taskStream.Dispose() }
