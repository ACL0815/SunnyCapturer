Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$script:MainRoot = 'C:\Users\Axel_desktop\.t3\projects\kapture'
$script:ArtifactsRoot = Join-Path $script:MainRoot 'artifacts'
$script:PreparationRoot = Join-Path $script:ArtifactsRoot 'check-return-deployment-prep'
$script:StandardPath = Join-Path $script:ArtifactsRoot 'KairosCapture-win-x64'

function Get-CheckReturnCommand {
    'pwsh -NoProfile -File "C:\Users\Axel_desktop\.t3\projects\kapture\docs\diagnostics\2026-10-29-check-return-hotkey\deployment\Deploy-CheckReturn.ps1"'
}

function Stop-Pending([string]$Reason) {
    $error = [InvalidOperationException]::new($Reason)
    $error.Data['CheckReturnPending'] = $true
    throw $error
}

function Assert-NoReparse([string]$Path) {
    $current = [IO.Path]::GetFullPath($Path)
    while ($current) {
        if (Test-Path -LiteralPath $current) {
            $item = Get-Item -LiteralPath $current -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { Stop-Pending "Reparse point rejected at $current" }
        }
        $current = [IO.Path]::GetDirectoryName($current)
    }
}

function Assert-CheckReturnArtifactPath([string]$Path) {
    if (-not [IO.Path]::IsPathFullyQualified($Path) -or $Path -notmatch '^[A-Za-z]:[\\/]') {
        Stop-Pending 'An absolute local path is required.'
    }
    $full = [IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
    if ($full.Substring(2).Contains(':') -or -not $full.StartsWith($script:ArtifactsRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
        Stop-Pending 'The path must be a child of the fixed main artifacts directory.'
    }
    Assert-NoReparse $full
    $full
}

function Test-PathOverlap([string]$Left, [string]$Right) {
    $Left.Equals($Right, [StringComparison]::OrdinalIgnoreCase) -or
    $Left.StartsWith($Right + '\', [StringComparison]::OrdinalIgnoreCase) -or
    $Right.StartsWith($Left + '\', [StringComparison]::OrdinalIgnoreCase)
}

function New-CheckReturnContext([string]$ReadyReleasePath, [string]$EvidenceDirectory) {
    $ready = Assert-CheckReturnArtifactPath $ReadyReleasePath
    $evidence = Assert-CheckReturnArtifactPath $EvidenceDirectory
    if (Test-PathOverlap $ready $script:StandardPath) { Stop-Pending 'Ready release and standard target overlap.' }
    if (Test-PathOverlap $ready $script:PreparationRoot) { Stop-Pending 'Ready release overlaps deployment evidence.' }
    if (-not $evidence.StartsWith($script:PreparationRoot + '\', [StringComparison]::OrdinalIgnoreCase)) {
        Stop-Pending 'Evidence must be below artifacts\check-return-deployment-prep.'
    }
    $stamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff') + '-' + [Guid]::NewGuid().ToString('N')
    @{
        Ready = $ready
        Standard = $script:StandardPath
        Exe = Join-Path $script:StandardPath 'KairosCapture.exe'
        Evidence = Join-Path $evidence $stamp
        Stage = Join-Path $script:ArtifactsRoot ('KairosCapture-check-return-stage-' + $stamp)
        Backup = Join-Path $script:ArtifactsRoot ('KairosCapture-win-x64-before-check-return-' + $stamp)
        RollbackStage = Join-Path $script:ArtifactsRoot ('KairosCapture-check-return-rollback-' + $stamp)
        FailedRelease = Join-Path $script:ArtifactsRoot ('KairosCapture-check-return-retained-' + $stamp)
        SettingsPath = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'KairosCapture\settings.json'
        HmacKey = [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
        Expected = $null
        Token = $null
        Lock = $null
        Handle = $null
        Successor = $null
        Baseline = $null
    }
}

function Get-ReleaseTree([string]$Directory) {
    $root = Assert-CheckReturnArtifactPath $Directory
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { Stop-Pending "Release directory is pending existence at $root" }
    $queue = [Collections.Generic.Queue[string]]::new()
    $entries = [Collections.Generic.List[object]]::new()
    $queue.Enqueue($root)
    while ($queue.Count) {
        $directoryPath = $queue.Dequeue()
        Assert-NoReparse $directoryPath
        foreach ($item in Get-ChildItem -LiteralPath $directoryPath -Force) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { Stop-Pending 'Release contains a reparse point.' }
            $relative = [IO.Path]::GetRelativePath($root, $item.FullName)
            if ($item.PSIsContainer) {
                $queue.Enqueue($item.FullName)
                $entries.Add([ordered]@{ Path = $relative; Directory = $true; Bytes = 0; Sha256 = $null })
            } else {
                $entries.Add([ordered]@{
                    Path = $relative; Directory = $false; Bytes = $item.Length
                    Sha256 = (Get-FileHash -LiteralPath $item.FullName -Algorithm SHA256).Hash
                })
            }
        }
    }
    @($entries | Sort-Object Path -CaseSensitive)
}

function Test-SameTree($Left, $Right) {
    (ConvertTo-Json -InputObject @($Left) -Compress -Depth 8) -ceq
    (ConvertTo-Json -InputObject @($Right) -Compress -Depth 8)
}

function Assert-ReleaseShape($Tree) {
    foreach ($name in @('KairosCapture.exe', 'KairosCapture.dll', 'KairosCapture.deps.json', 'KairosCapture.runtimeconfig.json')) {
        if (@($Tree | Where-Object { -not $_.Directory -and $_.Path -ceq $name -and $_.Bytes -gt 0 }).Count -ne 1) {
            Stop-Pending "The complete release must contain $name"
        }
    }
    if (@($Tree | Where-Object { [IO.Path]::GetFileName($_.Path) -match '^(settings\.json|\.settings-.*|accounts?\.json)$' }).Count) {
        Stop-Pending 'User settings or account data in a release directory are rejected.'
    }
}

function Get-SettingsSnapshot([string]$Path, [byte[]]$Key) {
    Assert-NoReparse $Path
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { Stop-Pending 'Existing user settings are required. No defaults are written.' }
    $bytes = [IO.File]::ReadAllBytes($Path)
    if ($bytes.Length -gt 4MB) { Stop-Pending 'Settings exceed the safe evidence size limit.' }
    $text = [Text.Encoding]::UTF8.GetString($bytes).TrimStart([char]0xFEFF)
    $document = [Text.Json.JsonDocument]::Parse($text)
    $hmac = [Security.Cryptography.HMACSHA256]::new($Key)
    try {
        if ($document.RootElement.ValueKind -ne [Text.Json.JsonValueKind]::Object) { Stop-Pending 'Settings must be one JSON object.' }
        $names = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        $fields = [Collections.Generic.List[object]]::new()
        $diagnostics = $null
        $welcome = $null
        $hotkeyKind = 'Missing'
        foreach ($property in $document.RootElement.EnumerateObject()) {
            if (-not $names.Add($property.Name)) { Stop-Pending 'Duplicate settings fields are ambiguous.' }
            $raw = [Text.Encoding]::UTF8.GetBytes($property.Value.GetRawText())
            $fields.Add([ordered]@{
                Name = $property.Name; Value = '<redacted>'
                ComparisonHmacSha256 = [Convert]::ToHexString($hmac.ComputeHash($raw))
            })
            if ($property.Name -ceq 'OverlayDiagnosticsEnabled') { $diagnostics = $property.Value.ValueKind -eq [Text.Json.JsonValueKind]::True }
            if ($property.Name -ceq 'WelcomeShown') { $welcome = $property.Value.ValueKind -eq [Text.Json.JsonValueKind]::True }
            if ($property.Name -ceq 'CheckReturnHotkey') { $hotkeyKind = $property.Value.ValueKind.ToString() }
        }
        [ordered]@{
            Sha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
            Bytes = $bytes.Length
            Fields = @($fields | Sort-Object Name -CaseSensitive)
            OverlayDiagnosticsEnabled = $diagnostics
            WelcomeShown = $welcome
            CheckReturnHotkey = [ordered]@{ PersistedKind = $hotkeyKind; PersistedValue = '<redacted>'; EffectiveRuntimeValue = 'Not loaded' }
            ComparisonKey = 'Random per run, memory only. Field HMACs cannot be compared across runs.'
        }
    } finally { $document.Dispose(); $hmac.Dispose() }
}

function Compare-CheckReturnSettings($Before, $After) {
    $left = @($Before.Fields | Where-Object Name -CNE 'CheckReturnHotkey')
    $right = @($After.Fields | Where-Object Name -CNE 'CheckReturnHotkey')
    [ordered]@{
        WholeFileSha256Equal = $Before.Sha256 -ceq $After.Sha256
        AllFieldsEqual = (ConvertTo-Json -InputObject @($Before.Fields) -Compress) -ceq (ConvertTo-Json -InputObject @($After.Fields) -Compress)
        UnrelatedFieldsEqual = (ConvertTo-Json -InputObject $left -Compress) -ceq (ConvertTo-Json -InputObject $right -Compress)
        DiagnosticsStillTrue = $After.OverlayDiagnosticsEnabled -eq $true
    }
}

function Get-DefaultDeclarationEvidence {
    $path = Join-Path $script:MainRoot 'src\KairosCapture\AppSettings.cs'
    $source = Get-Content -LiteralPath $path -Raw
    $match = [regex]::Match($source, 'public\s+string\??\s+CheckReturnHotkey\s*\{\s*get;\s*set;\s*\}\s*=\s*"LeftAlt\+Tab"\s*;')
    [ordered]@{
        ExpectedMissingPropertyDefault = 'LeftAlt+Tab'
        SourcePath = $path
        SourceSha256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        SourceDeclarationObserved = $match.Success
        Declaration = $(if ($match.Success) { $match.Value } else { $null })
        EvidenceKind = 'Source declaration only. This does not prove the staged binary or effective runtime configuration.'
        OfflineSettingsLoad = 'Pending. Deployment never loads or executes the ready assembly for this check.'
    }
}

function Test-CheckReturnWindowInventory($Inventory, [int]$TargetPid, [bool]$ThreadsStable) {
    $reasons = [Collections.Generic.List[string]]::new()
    if (-not $Inventory.Completed -or $Inventory.Errors.Count -gt 0 -or -not $ThreadsStable) { $reasons.Add('Window enumeration or thread stability is uncertain.') }
    $target = @($Inventory.Windows | Where-Object Pid -EQ $TargetPid)
    if ($TargetPid -gt 0 -and $target.Count -eq 0) { $reasons.Add('No product windows were observable for the live identity.') }
    $byHandle = @{}
    foreach ($window in $Inventory.Windows) { $byHandle[[long]$window.Hwnd] = $window }
    $summary = [Collections.Generic.List[object]]::new()
    foreach ($window in $target) {
        $signature = $window.Title -match '(?i)RegionOverlay|auf dem Bildschirm bearbeiten|Speichern|Save|Ausgabe|Output' -or $window.Class -match '(?i)RegionOverlay'
        if (-not $window.Exists -or -not $window.MetadataKnown -or $signature -or $window.Visible -or $window.FullScreen) {
            $reasons.Add('A product window may be an overlay, dialog, visible window, or full-screen window.')
        }
        if ($window.Visible -and $window.CloakHresult -ne 0) { $reasons.Add('Visible product window cloaking is uncertain.') }
        foreach ($relatedHandle in @($window.Owner, $window.Parent)) {
            if ($relatedHandle -ne 0 -and -not $byHandle.ContainsKey([long]$relatedHandle)) { $reasons.Add('A product owner or parent is missing from the window inventory.') }
        }
        $summary.Add([ordered]@{ Hwnd = $window.Hwnd; Pid = $window.Pid; Class = $window.Class; Title = '<redacted>'; OverlaySignature = $signature; Visible = $window.Visible; FullScreen = $window.FullScreen; MetadataKnown = $window.MetadataKnown })
    }
    foreach ($window in $Inventory.Windows) {
        if ($window.Pid -eq $TargetPid) { continue }
        $pendingHandles = [Collections.Generic.Queue[long]]::new()
        $pendingHandles.Enqueue([long]$window.Owner)
        $pendingHandles.Enqueue([long]$window.Parent)
        $seen = [Collections.Generic.HashSet[long]]::new()
        while ($pendingHandles.Count) {
            $handle = $pendingHandles.Dequeue()
            if ($handle -eq 0 -or -not $seen.Add($handle)) { continue }
            if (-not $byHandle.ContainsKey($handle)) { continue }
            $ancestor = $byHandle[$handle]
            if ($ancestor.Pid -eq $TargetPid -and $TargetPid -gt 0) { $reasons.Add('A window of another process is associated with the product.'); break }
            $pendingHandles.Enqueue([long]$ancestor.Owner)
            $pendingHandles.Enqueue([long]$ancestor.Parent)
        }
    }
    [ordered]@{ TrustedNoOverlay = $reasons.Count -eq 0; Reasons = $reasons.ToArray(); ProductWindows = $summary.ToArray(); Signal = 'Fresh native enumeration. Historical R3 logs are never a no-overlay fallback.' }
}

function Get-CheckReturnGuardDecision($Facts, $ExpectedToken = $null) {
    $reasons = [Collections.Generic.List[string]]::new()
    if (-not $Facts.IdentityTrusted) { $reasons.Add('Exact process identity or absence is not established.') }
    if (-not $Facts.SettingsUnchanged) { $reasons.Add('User settings changed since the baseline.') }
    if (-not $Facts.NoOverlay.TrustedNoOverlay) { $reasons.Add('No-overlay evidence is untrustworthy or ambiguous.') }
    if (-not $Facts.InputKnown -or $Facts.IdleSeconds -lt 120) { $reasons.Add('GetLastInputInfo does not establish at least 120 seconds of idle time.') }
    if ($null -ne $ExpectedToken -and $Facts.InputToken -ne $ExpectedToken) { $reasons.Add('Input resumed after the initial gate.') }
    if ($Facts.SampleAgeMilliseconds -gt 2000 -or $Facts.SampleAgeMilliseconds -lt 0) { $reasons.Add('The gate sample is stale.') }
    [ordered]@{ Allowed = $reasons.Count -eq 0; Reasons = $reasons.ToArray(); InputToken = $Facts.InputToken; Facts = $Facts }
}

function Get-ProductIdentities {
    $candidates = @(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe' OR Name='dotnet.exe'")
    $result = [Collections.Generic.List[object]]::new()
    foreach ($candidate in $candidates) {
        if ($candidate.Name -ieq 'dotnet.exe') {
            if ($null -eq $candidate.CommandLine) { Stop-Pending 'An unreadable dotnet process makes product identity ambiguous.' }
            if ($candidate.CommandLine -notmatch '(?i)KairosCapture(?:\.dll|\.exe)') { continue }
        }
        $process = Get-Process -Id $candidate.ProcessId -ErrorAction Stop
        try {
            $nativeTicks = $process.StartTime.ToUniversalTime().Ticks
            $cimTicks = $candidate.CreationDate.ToUniversalTime().Ticks
            if (-not $process.Path -or -not $candidate.ExecutablePath -or $process.Path -ine $candidate.ExecutablePath -or [Math]::Abs($nativeTicks - $cimTicks) -gt 10) {
                Stop-Pending 'Native and CIM process identities disagree.'
            }
            $result.Add([ordered]@{ Pid = [int]$candidate.ProcessId; Path = $process.Path; CreationTicks = $nativeTicks; CreationUtc = $process.StartTime.ToUniversalTime().ToString('O'); SessionId = $process.SessionId })
        } finally { $process.Dispose() }
    }
    $result.ToArray()
}

function Test-IdentityEqual($Left, $Right) {
    $null -ne $Left -and $null -ne $Right -and $Left.Pid -eq $Right.Pid -and
    $Left.CreationTicks -eq $Right.CreationTicks -and $Left.Path -ieq $Right.Path -and $Left.SessionId -eq $Right.SessionId
}

function Get-LiveGuardFacts($Context, [string]$Mode) {
    $sampleStart = [CheckReturnDeployment.Native]::ReadInput()
    $identitiesBefore = @(Get-ProductIdentities)
    $expected = $(if ($Mode -eq 'Started') { $Context.Successor } else { $Context.Expected })
    $targetPid = $(if ($Mode -eq 'Stopped') { 0 } else { [int]$expected.Pid })
    $threadsBefore = @()
    $threadsAfter = @()
    if ($targetPid -gt 0) {
        $process = Get-Process -Id $targetPid
        try { $threadsBefore = @($process.Threads | ForEach-Object { [uint32]$_.Id } | Sort-Object) }
        finally { $process.Dispose() }
    }
    $inventory = [CheckReturnDeployment.Native]::Read([uint32]$targetPid, [uint32[]]$threadsBefore)
    if ($targetPid -gt 0) {
        $process = Get-Process -Id $targetPid
        try { $threadsAfter = @($process.Threads | ForEach-Object { [uint32]$_.Id } | Sort-Object) }
        finally { $process.Dispose() }
    }
    $identitiesAfter = @(Get-ProductIdentities)
    $sameProcess = $identitiesBefore.Count -eq 0 -and $identitiesAfter.Count -eq 0
    if ($Mode -ne 'Stopped') {
        $sameProcess = $identitiesBefore.Count -eq 1 -and $identitiesAfter.Count -eq 1 -and
            (Test-IdentityEqual $expected $identitiesBefore[0]) -and (Test-IdentityEqual $expected $identitiesAfter[0])
    }
    $snapshot = Get-SettingsSnapshot $Context.SettingsPath $Context.HmacKey
    $comparison = Compare-CheckReturnSettings $Context.Baseline.SettingsBefore $snapshot
    $finalInventory = [CheckReturnDeployment.Native]::Read([uint32]$targetPid, [uint32[]]$threadsAfter)
    $sampleEnd = [CheckReturnDeployment.Native]::ReadInput()
    $threadsStable = (ConvertTo-Json -InputObject $threadsBefore -Compress) -ceq (ConvertTo-Json -InputObject $threadsAfter -Compress)
    $noOverlay = Test-CheckReturnWindowInventory $inventory $targetPid $threadsStable
    $finalNoOverlay = Test-CheckReturnWindowInventory $finalInventory $targetPid $threadsStable
    if (-not $finalNoOverlay.TrustedNoOverlay -or
        (ConvertTo-Json -InputObject $noOverlay.ProductWindows -Compress) -cne (ConvertTo-Json -InputObject $finalNoOverlay.ProductWindows -Compress)) {
        $noOverlay.TrustedNoOverlay = $false
        $noOverlay.Reasons += 'The final window observation is uncertain or differs from the first observation.'
    }
    $facts = [ordered]@{
        IdentityTrusted = $sameProcess
        Identities = $identitiesAfter
        SettingsUnchanged = $comparison.WholeFileSha256Equal -and $comparison.UnrelatedFieldsEqual -and $comparison.DiagnosticsStillTrue
        SettingsAfter = $snapshot
        SettingsComparison = $comparison
        NoOverlay = $noOverlay
        InputKnown = $sampleStart.Known -and $sampleEnd.Known -and $sampleStart.Token -eq $sampleEnd.Token
        InputToken = $sampleEnd.Token
        IdleSeconds = $sampleEnd.IdleSeconds
        Desktop = $sampleEnd.Desktop
        SampleAgeMilliseconds = [Environment]::TickCount64 - $sampleStart.SampleTick
    }
    $decision = Get-CheckReturnGuardDecision $facts $Context.Token
    if ($decision.Allowed -and $null -eq $Context.Token) { $Context.Token = $decision.InputToken }
    $decision
}

function Get-LiveGuard($Context, [string]$Mode) {
    try { Get-LiveGuardFacts $Context $Mode }
    catch { [ordered]@{ Allowed = $false; Reasons = @('Fresh guard could not be established. ' + $_.Exception.Message); InputToken = $Context.Token; Facts = $null } }
}

function Assert-FinalInput($Context) {
    $sample = [CheckReturnDeployment.Native]::ReadInput()
    if (-not $sample.Known -or $sample.IdleSeconds -lt 120 -or $sample.Token -ne $Context.Token) {
        Stop-Pending 'The immediate input gate changed. No next mutation is allowed.'
    }
}

function Assert-CommitGate($Context, [string]$Mode) {
    $gate = Get-LiveGuard $Context $Mode
    if (-not $gate.Allowed) { Stop-Pending ($gate.Reasons -join ' ') }
    Assert-FinalInput $Context
}

function Assert-NoProductProcess {
    if (@(Get-ProductIdentities).Count) { Stop-Pending 'A product process appeared. No move or start is allowed.' }
}

function Assert-UnusedDestination([string]$Path) {
    $null = Assert-CheckReturnArtifactPath $Path
    if (Test-Path -LiteralPath $Path) { Stop-Pending "A unique destination already exists at $Path" }
}

function Move-WholeDirectory($Context, [string]$Source, [string]$Destination) {
    $sourcePath = Assert-CheckReturnArtifactPath $Source
    $destinationPath = Assert-CheckReturnArtifactPath $Destination
    if (Test-PathOverlap $sourcePath $destinationPath) { Stop-Pending 'Directory move paths overlap.' }
    if (-not (Test-Path -LiteralPath $sourcePath -PathType Container)) { Stop-Pending 'Whole-directory move source is missing.' }
    Assert-UnusedDestination $destinationPath
    Assert-NoProductProcess
    Assert-CommitGate $Context 'Stopped'
    Move-Item -LiteralPath $sourcePath -Destination $destinationPath -ErrorAction Stop
}

function Initialize-Live($Context) {
    if (-not $IsWindows) { Stop-Pending 'Windows PowerShell 7 is required.' }
    foreach ($path in @($Context.Ready, $Context.Standard, $Context.Stage, $Context.Backup, $Context.RollbackStage, $Context.FailedRelease, $Context.Evidence)) {
        $null = Assert-CheckReturnArtifactPath $path
    }
    foreach ($path in @($Context.Stage, $Context.Backup, $Context.RollbackStage, $Context.FailedRelease, $Context.Evidence)) { Assert-UnusedDestination $path }
    $runtimeOverrides = @(Get-ChildItem Env: | Where-Object Name -match '^(DOTNET|COREHOST|KAIROS)' | Select-Object -ExpandProperty Name)
    if ($runtimeOverrides.Count) { Stop-Pending 'Runtime or Kairos environment overrides are present. Values are not recorded.' }
    $release = @(Get-ReleaseTree $Context.Ready)
    Assert-ReleaseShape $release
    $standard = @(Get-ReleaseTree $Context.Standard)
    Assert-ReleaseShape $standard
    $settings = Get-SettingsSnapshot $Context.SettingsPath $Context.HmacKey
    if ($settings.OverlayDiagnosticsEnabled -ne $true) { Stop-Pending 'OverlayDiagnosticsEnabled must already be true. The script never changes it.' }
    if ($settings.WelcomeShown -ne $true) { Stop-Pending 'WelcomeShown must already be true to avoid the first-run balloon and settings write.' }
    $identities = @(Get-ProductIdentities)
    if ($identities.Count -ne 1 -or $identities[0].Path -ine $Context.Exe -or $identities[0].SessionId -ne [Diagnostics.Process]::GetCurrentProcess().SessionId) {
        Stop-Pending 'Exactly one standard-path Kairos process in this session is required.'
    }
    $Context.Expected = $identities[0]
    $Context.Handle = Get-Process -Id $Context.Expected.Pid
    $null = $Context.Handle.SafeHandle
    if ($Context.Handle.StartTime.ToUniversalTime().Ticks -ne $Context.Expected.CreationTicks -or $Context.Handle.Path -ine $Context.Exe) {
        Stop-Pending 'The held process handle has a different identity.'
    }
    if (-not ('CheckReturnDeployment.Native' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'Deployment.Native.cs') }
    $Context.Baseline = [ordered]@{
        OriginalIdentity = $Context.Expected
        SettingsBefore = $settings
        MissingPropertyDefaultEvidence = Get-DefaultDeclarationEvidence
        ReadyPath = $Context.Ready
        StandardPath = $Context.Standard
        ReleaseFiles = $release
        OriginalFiles = $standard
        BackupPath = $Context.Backup
        StagePath = $Context.Stage
        GracefulExit = 'Unavailable. MainWindow.OnClosing hides instead of exiting. No WM_CLOSE, tray command, or other user-window signal is sent.'
        StartMode = 'Shell Start-Process, hidden, no arguments, standard working directory.'
    }
    $Context.Baseline
}

function Open-LiveEvidence($Context) {
    $lockPath = Join-Path $script:PreparationRoot 'deployment.lock'
    Assert-NoReparse $lockPath
    $null = New-Item -ItemType Directory -Path $script:PreparationRoot -Force
    $Context.Lock = [IO.File]::Open($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    $null = New-Item -ItemType Directory -Path $Context.Evidence
    $Context.Evidence
}

function Save-LiveEvidence($Context, $Receipt) {
    if ($null -ne $Context.Lock) {
        $null = Assert-CheckReturnArtifactPath $Context.Evidence
        $Receipt | ConvertTo-Json -Depth 40 | Set-Content -LiteralPath (Join-Path $Context.Evidence 'deployment.json') -Encoding utf8
    }
}

function Invoke-LiveOperation($Context, [string]$Operation) {
    switch ($Operation) {
        'Stage' {
            $null = Assert-CheckReturnArtifactPath $Context.Ready
            Assert-UnusedDestination $Context.Stage
            $tree = @(Get-ReleaseTree $Context.Ready)
            if (-not (Test-SameTree $tree $Context.Baseline.ReleaseFiles)) { Stop-Pending 'Ready release changed before staging.' }
            Assert-CommitGate $Context 'Running'
            Copy-Item -LiteralPath $Context.Ready -Destination $Context.Stage -Recurse -ErrorAction Stop
            $staged = @(Get-ReleaseTree $Context.Stage)
            if (-not (Test-SameTree $staged $tree) -or -not (Test-SameTree @(Get-ReleaseTree $Context.Ready) $tree)) { Stop-Pending 'Stage or ready hash mismatch. The running instance is untouched.' }
            return [ordered]@{ Stage = $Context.Stage; Files = $staged }
        }
        'Stop' {
            if ($Context.Handle.HasExited -or $Context.Handle.Path -ine $Context.Exe -or $Context.Handle.StartTime.ToUniversalTime().Ticks -ne $Context.Expected.CreationTicks) {
                Stop-Pending 'The exact held process identity changed before stop.'
            }
            Assert-CommitGate $Context 'Running'
            $Context.Handle.Kill()
            if (-not $Context.Handle.WaitForExit(5000)) { throw 'The exact process did not exit within the bounded five-second wait.' }
            return [ordered]@{ Identity = $Context.Expected; ExitConfirmed = $true; Method = 'Termination through the retained exact process handle after a second fresh guard.' }
        }
        'Backup' {
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.Standard) $Context.Baseline.OriginalFiles)) { Stop-Pending 'The standard tree changed before backup.' }
            Move-WholeDirectory $Context $Context.Standard $Context.Backup
            return [ordered]@{ Backup = $Context.Backup; WholeDirectory = $true }
        }
        'Install' {
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.Stage) $Context.Baseline.ReleaseFiles)) { Stop-Pending 'The complete stage changed before install.' }
            Move-WholeDirectory $Context $Context.Stage $Context.Standard
            return [ordered]@{ Standard = $Context.Standard; WholeDirectory = $true }
        }
        'VerifyInstalled' {
            $actual = @(Get-ReleaseTree $Context.Standard)
            if (-not (Test-SameTree $actual $Context.Baseline.ReleaseFiles)) { throw 'The installed release hash inventory differs.' }
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.Backup) $Context.Baseline.OriginalFiles)) { throw 'The timestamped backup hash inventory differs.' }
            return [ordered]@{ ReleaseFiles = $actual; BackupPath = $Context.Backup; BackupVerified = $true }
        }
        'Start' {
            $null = Assert-CheckReturnArtifactPath $Context.Standard
            Assert-NoReparse $Context.Exe
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.Standard) $Context.Baseline.ReleaseFiles)) { throw 'The installed release changed before start.' }
            Assert-NoProductProcess
            Assert-CommitGate $Context 'Stopped'
            $started = Start-Process -FilePath $Context.Exe -WorkingDirectory $Context.Standard -WindowStyle Hidden -PassThru -ErrorAction Stop
            try {
                $Context.Successor = [ordered]@{ Pid = $started.Id; Path = $started.Path; CreationTicks = $started.StartTime.ToUniversalTime().Ticks; CreationUtc = $started.StartTime.ToUniversalTime().ToString('O'); SessionId = $started.SessionId }
            } finally { $started.Dispose() }
            if ($Context.Successor.Path -ine $Context.Exe -or $Context.Successor.CreationTicks -le $Context.Expected.CreationTicks) { throw 'Successor identity was not established.' }
            return $Context.Successor
        }
        'VerifySuccessor' {
            $identities = @(Get-ProductIdentities)
            if ($identities.Count -ne 1 -or -not (Test-IdentityEqual $Context.Successor $identities[0])) { throw 'Exactly one standard-path successor was not observed.' }
            $settings = Get-SettingsSnapshot $Context.SettingsPath $Context.HmacKey
            $comparison = Compare-CheckReturnSettings $Context.Baseline.SettingsBefore $settings
            $result = [ordered]@{ Successor = $identities[0]; SettingsAfter = $settings; SettingsComparison = $comparison; RuntimeAcceptance = 'Pending. Immediate process identity does not prove startup completion or Check behavior.' }
            if (-not $comparison.WholeFileSha256Equal -or -not $comparison.UnrelatedFieldsEqual -or -not $comparison.DiagnosticsStillTrue) {
                $error = [InvalidOperationException]::new('Post-start settings changed. The script does not rewrite or restore user settings.')
                $error.Data['Evidence'] = $result
                throw $error
            }
            return $result
        }
        'RollbackCopy' {
            Assert-UnusedDestination $Context.RollbackStage
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.Backup) $Context.Baseline.OriginalFiles)) { Stop-Pending 'Rollback backup hashes differ.' }
            Assert-NoProductProcess
            Assert-CommitGate $Context 'Stopped'
            Copy-Item -LiteralPath $Context.Backup -Destination $Context.RollbackStage -Recurse -ErrorAction Stop
            if (-not (Test-SameTree @(Get-ReleaseTree $Context.RollbackStage) $Context.Baseline.OriginalFiles)) { throw 'Rollback stage is incomplete.' }
            return [ordered]@{ CompleteRollbackStage = $Context.RollbackStage; BackupRetained = $Context.Backup }
        }
        'RollbackPark' {
            if (Test-Path -LiteralPath $Context.Standard) { Move-WholeDirectory $Context $Context.Standard $Context.FailedRelease }
            return [ordered]@{ RetainedNewRelease = $Context.FailedRelease }
        }
        'RollbackRestore' {
            Move-WholeDirectory $Context $Context.RollbackStage $Context.Standard
            return [ordered]@{ Restored = Test-SameTree @(Get-ReleaseTree $Context.Standard) $Context.Baseline.OriginalFiles; Restarted = $false; BackupRetained = $Context.Backup }
        }
        default { throw "Unknown deployment operation $Operation" }
    }
}

function Close-Live($Context) {
    if ($null -ne $Context.Handle) { $Context.Handle.Dispose() }
    if ($null -ne $Context.Lock) { $Context.Lock.Dispose() }
    [Array]::Clear($Context.HmacKey, 0, $Context.HmacKey.Length)
}

function Get-LiveFinalObservation($Context) {
    if ($null -eq $Context.Baseline) { return $null }
    $snapshot = Get-SettingsSnapshot $Context.SettingsPath $Context.HmacKey
    $identities = @(Get-ProductIdentities)
    [ordered]@{
        SettingsAfter = $snapshot
        SettingsComparison = Compare-CheckReturnSettings $Context.Baseline.SettingsBefore $snapshot
        CurrentIdentities = $identities
        SuccessorIdentityStillObserved = $null -ne $Context.Successor -and $identities.Count -eq 1 -and (Test-IdentityEqual $Context.Successor $identities[0])
        BackupPath = $Context.Backup
        BackupPresent = Test-Path -LiteralPath $Context.Backup -PathType Container
        SettingsWritesByDeployment = 0
    }
}

function New-CheckReturnLiveAdapter($Context) {
    @{
        Context = $Context
        Initialize = { param($ctx) Initialize-Live $ctx }
        Gate = { param($ctx, $mode) Get-LiveGuard $ctx $mode }
        OpenEvidence = { param($ctx) Open-LiveEvidence $ctx }
        Persist = { param($ctx, $receipt) Save-LiveEvidence $ctx $receipt }
        Operation = { param($ctx, $operation) Invoke-LiveOperation $ctx $operation }
        Observe = { param($ctx) Get-LiveFinalObservation $ctx }
        Close = { param($ctx) Close-Live $ctx }
    }
}

function Invoke-CheckReturnDeployment($Adapter, [switch]$PreflightOnly) {
    $receipt = [ordered]@{
        Status = 'Pending'; State = 'Preflight'; StartedUtc = [DateTime]::UtcNow.ToString('O')
        PreflightOnly = [bool]$PreflightOnly; StopAttempted = $false; StartAttempted = $false
        Command = Get-CheckReturnCommand
        Events = [Collections.Generic.List[object]]::new()
        EvidencePath = $null; Baseline = $null; Verification = $null; FailureEvidence = $null
        Reason = $null; Recovery = $null; FinalObservation = $null
    }
    $mode = 'Running'
    $backupComplete = $false
    try {
        $receipt.Baseline = & $Adapter.Initialize $Adapter.Context
        $gate = & $Adapter.Gate $Adapter.Context $mode
        $receipt.Events.Add([ordered]@{ Operation = 'Preflight'; Gate = $gate })
        if (-not $gate.Allowed) { Stop-Pending ($gate.Reasons -join ' ') }
        if ($PreflightOnly) { $receipt.Status = 'Ready'; return $receipt }
        $receipt.EvidencePath = & $Adapter.OpenEvidence $Adapter.Context
        foreach ($step in @(
            @{ Name = 'Stage'; State = 'Staged' },
            @{ Name = 'Stop'; State = 'Stopped' },
            @{ Name = 'Backup'; State = 'BackedUp' },
            @{ Name = 'Install'; State = 'Installed' },
            @{ Name = 'VerifyInstalled'; State = 'VerifiedFiles' },
            @{ Name = 'Start'; State = 'Started' },
            @{ Name = 'VerifySuccessor'; State = 'VerifiedSuccessor' }
        )) {
            & $Adapter.Persist $Adapter.Context $receipt
            $gate = & $Adapter.Gate $Adapter.Context $mode
            $event = [ordered]@{ Operation = $step.Name; Gate = $gate; Completed = $false; Data = $null }
            $receipt.Events.Add($event)
            if (-not $gate.Allowed) { Stop-Pending ($gate.Reasons -join ' ') }
            if ($step.Name -eq 'Stop') { $receipt.StopAttempted = $true }
            if ($step.Name -eq 'Start') { $receipt.StartAttempted = $true }
            $event.Data = & $Adapter.Operation $Adapter.Context $step.Name
            $event.Completed = $true
            $receipt.State = $step.State
            if ($step.Name -eq 'Stop') { $mode = 'Stopped' }
            if ($step.Name -eq 'Backup') { $backupComplete = $true }
            if ($step.Name -eq 'Start') { $mode = 'Started' }
            if ($step.Name -eq 'VerifySuccessor') { $receipt.Verification = $event.Data }
        }
        $receipt.Status = 'Deployed'
        $receipt.Reason = 'Whole release installed. User acceptance and runtime default loading remain pending.'
    } catch {
        $receipt.Reason = $_.Exception.Message
        $pending = $_.Exception.Data.Contains('CheckReturnPending') -or $receipt.State -eq 'Preflight'
        $receipt.Status = $(if ($pending) { 'Pending' } else { 'Failed' })
        if ($_.Exception.Data.Contains('Evidence')) { $receipt.FailureEvidence = $_.Exception.Data['Evidence'] }
        if ($backupComplete -and -not $receipt.StartAttempted -and -not $pending) {
            try {
                $recovery = [Collections.Generic.List[object]]::new()
                $receipt.Recovery = $recovery
                foreach ($operation in @('RollbackCopy', 'RollbackPark', 'RollbackRestore')) {
                    & $Adapter.Persist $Adapter.Context $receipt
                    $gate = & $Adapter.Gate $Adapter.Context 'Stopped'
                    $entry = [ordered]@{ Operation = $operation; Gate = $gate; Completed = $false; Data = $null }
                    $recovery.Add($entry)
                    if (-not $gate.Allowed) { Stop-Pending 'Rollback is pending because a safety gate changed. No further mutation ran.' }
                    $entry.Data = & $Adapter.Operation $Adapter.Context $operation
                    $entry.Completed = $true
                }
                $receipt.State = 'RestoredStopped'
            } catch {
                $receipt.Reason += ' Recovery stopped. ' + $_.Exception.Message
                if ($_.Exception.Data.Contains('CheckReturnPending')) { $receipt.Status = 'Pending' }
            }
        }
    } finally {
        $receipt['CompletedUtc'] = [DateTime]::UtcNow.ToString('O')
        if (-not $PreflightOnly) {
            try {
                $receipt.FinalObservation = & $Adapter.Observe $Adapter.Context
                if ($receipt.Status -eq 'Deployed' -and
                    (-not $receipt.FinalObservation.SettingsComparison.WholeFileSha256Equal -or
                     -not $receipt.FinalObservation.SettingsComparison.UnrelatedFieldsEqual -or
                     -not $receipt.FinalObservation.SettingsComparison.DiagnosticsStillTrue -or
                     -not $receipt.FinalObservation.SuccessorIdentityStillObserved)) {
                    $receipt.Status = 'Failed'
                    $receipt.Reason = 'The final read-only settings or successor observation changed after verification. No further mutation ran.'
                }
            } catch {
                $receipt.FinalObservation = [ordered]@{ Pending = $_.Exception.Message }
                if ($receipt.Status -eq 'Deployed') { $receipt.Status = 'Pending'; $receipt.Reason = 'The final read-only settings or successor observation is unavailable. No further mutation ran.' }
            }
            try { & $Adapter.Persist $Adapter.Context $receipt } catch { $receipt.Reason += ' Evidence persistence failed. ' + $_.Exception.Message; $receipt.Status = 'Failed' }
        }
        & $Adapter.Close $Adapter.Context
    }
    $receipt
}

Export-ModuleMember -Function Get-CheckReturnCommand, New-CheckReturnContext, New-CheckReturnLiveAdapter, Invoke-CheckReturnDeployment, Get-CheckReturnGuardDecision, Test-CheckReturnWindowInventory, Assert-CheckReturnArtifactPath, Get-SettingsSnapshot, Compare-CheckReturnSettings
