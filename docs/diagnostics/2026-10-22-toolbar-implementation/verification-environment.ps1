function Invoke-ToolbarProcess {
    param([string]$Executable, [string[]]$Arguments, [string]$WorkingDirectory,
        [string]$Stdout, [string]$Stderr, [int]$Timeout = 0)
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = $Executable
    $start.WorkingDirectory = $WorkingDirectory
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($argument in $Arguments) { $start.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $start
    $processStarted = $false
    try {
        [void]$process.Start()
        $processStarted = $true
        $id = $process.Id
        $started = $process.StartTime.ToUniversalTime().ToString('O')
        $stdoutRead = $process.StandardOutput.ReadToEndAsync()
        $stderrRead = $process.StandardError.ReadToEndAsync()
        $timedOut = $false
        if ($Timeout -gt 0) {
            if (-not $process.WaitForExit($Timeout)) { $process.Kill($true); $timedOut = $true }
        }
        $process.WaitForExit()
        [IO.File]::WriteAllText($Stdout, $stdoutRead.GetAwaiter().GetResult())
        [IO.File]::WriteAllText($Stderr, $stderrRead.GetAwaiter().GetResult())
        return [pscustomobject]@{ Id = $id; StartTimeUtc = $started; ExitCode = $process.ExitCode;
            HasExited = $process.HasExited; TimedOut = $timedOut }
    }
    finally {
        if ($processStarted -and -not $process.HasExited) { $process.Kill($true); $process.WaitForExit() }
        $process.Dispose()
    }
}

function Initialize-ToolbarVerification {
    param([string]$Checkout, [string]$OutputDirectory, [string]$DotnetPath)
    $sdkConfig = Get-Content -LiteralPath (Join-Path $Checkout 'global.json') -Raw | ConvertFrom-Json
    if (-not $DotnetPath) {
        $marker = Join-Path $Checkout '.tools\dotnet-sdk-path.txt'
        if (Test-Path -LiteralPath $marker) { $DotnetPath = (Get-Content -LiteralPath $marker -Raw).Trim() }
        else { $DotnetPath = (Get-Command dotnet -ErrorAction Stop).Source }
    }
    $sdk = (Resolve-Path -LiteralPath $DotnetPath).Path
    $output = [IO.Path]::GetFullPath($OutputDirectory)
    $allowed = [IO.Path]::GetFullPath((Join-Path $Checkout 'docs\diagnostics')) + [IO.Path]::DirectorySeparatorChar
    if (-not $output.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Outputs must remain beneath this checkout docs/diagnostics.' }
    foreach ($directory in @('', 'bin', 'obj', 'temp', 'dotnet-home', 'nuget-packages', 'nuget-http', 'nuget-plugins', 'diagnostic-logs', 'self-test', 'fixture')) {
        New-Item -ItemType Directory -Path (Join-Path $output $directory) -Force | Out-Null
    }
    $environment = [ordered]@{
        DOTNET_ROOT = Split-Path -Parent $sdk
        DOTNET_CLI_HOME = Join-Path $output 'dotnet-home'
        DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
        DOTNET_NOLOGO = '1'
        DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
        DOTNET_BUNDLE_EXTRACT_BASE_DIR = Join-Path $output 'temp'
        NUGET_PACKAGES = Join-Path $output 'nuget-packages'
        NUGET_HTTP_CACHE_PATH = Join-Path $output 'nuget-http'
        NUGET_PLUGINS_CACHE_PATH = Join-Path $output 'nuget-plugins'
        MSBUILDDISABLENODEREUSE = '1'
        KAIROS_DIAGNOSTIC_LOG_DIRECTORY = Join-Path $output 'diagnostic-logs'
        TEMP = Join-Path $output 'temp'
        TMP = Join-Path $output 'temp'
    }
    foreach ($name in $environment.Keys) { [Environment]::SetEnvironmentVariable($name, $environment[$name], 'Process') }
    $version = (& $sdk --version).Trim()
    if ($LASTEXITCODE -ne 0) { throw "SDK cannot resolve global.json $($sdkConfig.sdk.version). Supply -DotnetPath." }
    $required = [version]$sdkConfig.sdk.version
    $actual = [version]$version
    if ($actual.Major -ne $required.Major -or $actual.Minor -ne $required.Minor -or
        [Math]::Floor($actual.Build / 100) -ne [Math]::Floor($required.Build / 100) -or $actual.Build -lt $required.Build) {
        throw "Resolved SDK $version does not satisfy this runner's global.json latestPatch policy $required. Supply -DotnetPath."
    }
    return [pscustomobject]@{ Sdk = $sdk; Version = $version; Output = $output; Environment = $environment }
}
