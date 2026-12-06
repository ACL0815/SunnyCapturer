#Requires -Version 7.4
[CmdletBinding()]
param(
    [string]$OutputDirectory = 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\verification'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Import-Module (Join-Path $PSScriptRoot 'CheckReturn.Deployment.psm1') -Force
$output = Assert-CheckReturnArtifactPath $OutputDirectory
$allowed = 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\check-return-deployment-prep\'
if (-not $output.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Test output must stay inside the preparation directory.' }
$null = New-Item -ItemType Directory -Path $output -Force
$checks = [Collections.Generic.List[object]]::new()

function Assert-Check([string]$Name, [bool]$Condition) {
    $checks.Add([ordered]@{ Name = $Name; Passed = $Condition })
    if (-not $Condition) { throw "Failed assertion $Name" }
}

function New-GoodFacts {
    @{
        IdentityTrusted = $true; SettingsUnchanged = $true
        NoOverlay = @{ TrustedNoOverlay = $true }
        InputKnown = $true; IdleSeconds = 120.0; InputToken = [uint32]12345
        SampleAgeMilliseconds = 5
    }
}

function New-FakeAdapter([int]$BlockAt = -1, [string]$FailOperation = '', [int]$BlockRecoveryAt = -1, [string]$PendingOperation = '', [string]$FinalObservationMode = 'Good') {
    @{
        Context = @{
            GateIndex = 0; BlockAt = $BlockAt; FailOperation = $FailOperation; BlockRecoveryAt = $BlockRecoveryAt
            RecoveryGateIndex = 0; PendingOperation = $PendingOperation
            InRecovery = $false; FinalObservationMode = $FinalObservationMode; Operations = [Collections.Generic.List[string]]::new()
            Modes = [Collections.Generic.List[string]]::new(); PersistCount = 0; OpenCount = 0; Closed = $false
        }
        Initialize = { param($ctx) @{ SettingsBefore = @{ Sha256 = 'fixture'; OverlayDiagnosticsEnabled = $true }; BackupPath = 'simulated-backup'; ReleaseFiles = @() } }
        Gate = {
            param($ctx, $mode)
            $ctx.Modes.Add($mode)
            $facts = New-GoodFacts
            if ($ctx.InRecovery) {
                if ($ctx.RecoveryGateIndex -eq $ctx.BlockRecoveryAt) { $facts.InputToken = 12346 }
                $ctx.RecoveryGateIndex++
            } else {
                if ($ctx.GateIndex -eq $ctx.BlockAt) { $facts.InputToken = 12346 }
                $ctx.GateIndex++
            }
            Get-CheckReturnGuardDecision $facts 12345
        }
        OpenEvidence = { param($ctx) $ctx.OpenCount++; 'simulated-receipt-only' }
        Persist = { param($ctx, $receipt) $ctx.PersistCount++ }
        Operation = {
            param($ctx, $operation)
            $ctx.Operations.Add($operation)
            if ($operation -eq $ctx.PendingOperation) {
                $error = [InvalidOperationException]::new('Injected immediate commit-gate refusal.')
                $error.Data['CheckReturnPending'] = $true
                throw $error
            }
            if ($operation -eq $ctx.FailOperation) { $ctx.InRecovery = $true; throw 'Injected operation failure.' }
            @{ Simulated = $true; Operation = $operation; SettingsComparison = @{ UnrelatedFieldsEqual = $true } }
        }
        Observe = {
            param($ctx)
            if ($ctx.FinalObservationMode -eq 'Unavailable') { throw 'Injected final observation failure.' }
            @{
                Simulated = $true; SettingsWrites = 0
                SuccessorIdentityStillObserved = $ctx.FinalObservationMode -ne 'MissingSuccessor'
                SettingsComparison = @{ WholeFileSha256Equal = $ctx.FinalObservationMode -ne 'ChangedSettings'; UnrelatedFieldsEqual = $true; DiagnosticsStillTrue = $true }
            }
        }
        Close = { param($ctx) $ctx.Closed = $true }
    }
}

function New-Window([hashtable]$Overrides = @{}) {
    $window = @{
        Hwnd = [long]100; Owner = [long]0; Parent = [long]0; Pid = 77; Thread = 1
        Title = 'Kairos Capture settings'; Class = 'HwndWrapper'; Source = 'EnumWindows'
        Visible = $false; Exists = $true; MetadataKnown = $true; FullScreen = $false; CloakHresult = 0
    }
    foreach ($key in $Overrides.Keys) { $window[$key] = $Overrides[$key] }
    [pscustomobject]$window
}

try {
    foreach ($file in Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object Extension -In '.ps1', '.psm1') {
        $tokens = $null
        $parseErrors = $null
        $null = [Management.Automation.Language.Parser]::ParseFile($file.FullName, [ref]$tokens, [ref]$parseErrors)
        Assert-Check ('PowerShell syntax ' + $file.Name) (@($parseErrors).Count -eq 0)
    }
    if (-not ('CheckReturnDeployment.Native' -as [type])) { Add-Type -Path (Join-Path $PSScriptRoot 'Deployment.Native.cs') }
    Assert-Check 'Native helper compiles without invoking any native method' ($null -ne ('CheckReturnDeployment.Native' -as [type]))

    Assert-Check '120-second boundary is accepted in pure control' (Get-CheckReturnGuardDecision (New-GoodFacts) 12345).Allowed
    foreach ($case in @(
        @{ Name = '119.999 seconds'; Field = 'IdleSeconds'; Value = 119.999 },
        @{ Name = 'unknown input'; Field = 'InputKnown'; Value = $false },
        @{ Name = 'changed input token'; Field = 'InputToken'; Value = [uint32]12346 },
        @{ Name = 'unknown identity'; Field = 'IdentityTrusted'; Value = $false },
        @{ Name = 'changed settings'; Field = 'SettingsUnchanged'; Value = $false },
        @{ Name = 'ambiguous no-overlay'; Field = 'NoOverlay'; Value = @{ TrustedNoOverlay = $false } },
        @{ Name = 'stale sample'; Field = 'SampleAgeMilliseconds'; Value = 2001 },
        @{ Name = 'invalid sample clock'; Field = 'SampleAgeMilliseconds'; Value = -1 }
    )) {
        $facts = New-GoodFacts
        $facts[$case.Field] = $case.Value
        Assert-Check ('Refuse ' + $case.Name) (-not (Get-CheckReturnGuardDecision $facts 12345).Allowed)
    }

    $inventory = @{ Completed = $true; Errors = @(); Windows = @(New-Window) }
    Assert-Check 'Hidden known window is the pure no-overlay control' (Test-CheckReturnWindowInventory $inventory 77 $true).TrustedNoOverlay
    foreach ($case in @(
        @{ Name = 'RegionOverlay title while hidden'; Changes = @{ Title = 'RegionOverlay' } },
        @{ Name = 'localized edit title while hidden'; Changes = @{ Title = 'Kairos Capture - auf dem Bildschirm bearbeiten' } },
        @{ Name = 'RegionOverlay class while hidden'; Changes = @{ Class = 'RegionOverlay' } },
        @{ Name = 'unknown visible Kairos window'; Changes = @{ Visible = $true; Title = 'Unrecognized' } },
        @{ Name = 'visible settings window'; Changes = @{ Visible = $true } },
        @{ Name = 'full-screen hidden Kairos window'; Changes = @{ FullScreen = $true } },
        @{ Name = 'missing metadata'; Changes = @{ MetadataKnown = $false } },
        @{ Name = 'destroyed window'; Changes = @{ Exists = $false } },
        @{ Name = 'missing owner'; Changes = @{ Owner = [long]9999 } }
    )) {
        $bad = @{ Completed = $true; Errors = @(); Windows = @(New-Window $case.Changes) }
        Assert-Check ('No-overlay refuses ' + $case.Name) (-not (Test-CheckReturnWindowInventory $bad 77 $true).TrustedNoOverlay)
    }
    Assert-Check 'No-overlay refuses unstable threads' (-not (Test-CheckReturnWindowInventory $inventory 77 $false).TrustedNoOverlay)
    foreach ($bad in @(
        @{ Completed = $false; Errors = @(); Windows = @(New-Window) },
        @{ Completed = $true; Errors = @('native failure'); Windows = @(New-Window) },
        @{ Completed = $true; Errors = @(); Windows = @() },
        @{ Completed = $true; Errors = @(); Windows = @((New-Window), (New-Window @{ Hwnd = [long]101; Pid = 88; Owner = [long]100 })) }
    )) {
        Assert-Check 'No-overlay refuses incomplete, absent, or foreign-associated windows' (-not (Test-CheckReturnWindowInventory $bad 77 $true).TrustedNoOverlay)
    }

    foreach ($path in @(
        'relative\release',
        'C:\Windows\KairosCapture',
        'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts',
        'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts-escape\release',
        'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\..\src',
        'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\release:stream',
        '\\server\share\release'
    )) {
        $rejected = $false
        try { $null = Assert-CheckReturnArtifactPath $path } catch { $rejected = $true }
        Assert-Check ('Reject unsafe path ' + $path) $rejected
    }
    $badContext = $false
    try { $null = New-CheckReturnContext -ReadyReleasePath 'C:\Users\Axel_desktop\.t3\projects\kapture\artifacts\KairosCapture-win-x64\nested' -EvidenceDirectory $output } catch { $badContext = $true }
    Assert-Check 'Reject overlapping release and fixed target' $badContext

    $preflight = New-FakeAdapter
    $preflightResult = Invoke-CheckReturnDeployment $preflight -PreflightOnly
    Assert-Check 'Preflight performs no operation, evidence open, or evidence persistence' ($preflightResult.Status -eq 'Ready' -and $preflight.Context.Operations.Count -eq 0 -and $preflight.Context.OpenCount -eq 0 -and $preflight.Context.PersistCount -eq 0 -and $preflight.Context.Closed)
    $pendingPreflight = New-FakeAdapter -BlockAt 0
    $pendingResult = Invoke-CheckReturnDeployment $pendingPreflight -PreflightOnly
    Assert-Check 'Denied preflight stays read-only' ($pendingResult.Status -eq 'Pending' -and $pendingPreflight.Context.OpenCount -eq 0 -and $pendingPreflight.Context.PersistCount -eq 0 -and $pendingPreflight.Context.Operations.Count -eq 0)

    $sequence = @('Stage', 'Stop', 'Backup', 'Install', 'VerifyInstalled', 'Start', 'VerifySuccessor')
    for ($gateIndex = 0; $gateIndex -le $sequence.Count; $gateIndex++) {
        $fake = New-FakeAdapter -BlockAt $gateIndex
        $result = Invoke-CheckReturnDeployment $fake
        $expected = @($sequence | Select-Object -First ([Math]::Max(0, $gateIndex - 1)))
        Assert-Check ("Changed input at boundary $gateIndex stops all subsequent operations") ($result.Status -eq 'Pending' -and ($fake.Context.Operations -join ',') -ceq ($expected -join ',') -and $null -eq $result.Recovery -and $fake.Context.Closed)
    }
    foreach ($name in @('Stage', 'Stop', 'Backup', 'Install', 'Start')) {
        $fake = New-FakeAdapter -PendingOperation $name
        $result = Invoke-CheckReturnDeployment $fake
        Assert-Check ("Immediate commit gate refusal at $name starts no later operation or rollback") ($result.Status -eq 'Pending' -and $fake.Context.Operations[-1] -eq $name -and $null -eq $result.Recovery)
    }

    $failedInstall = New-FakeAdapter -FailOperation 'Install'
    $failedResult = Invoke-CheckReturnDeployment $failedInstall
    Assert-Check 'Failed swap uses whole-release recovery and never starts a process' ($failedResult.Status -eq 'Failed' -and $failedResult.State -eq 'RestoredStopped' -and ($failedInstall.Context.Operations -join ',') -eq 'Stage,Stop,Backup,Install,RollbackCopy,RollbackPark,RollbackRestore')
    for ($recoveryIndex = 0; $recoveryIndex -lt 3; $recoveryIndex++) {
        $fake = New-FakeAdapter -FailOperation 'Install' -BlockRecoveryAt $recoveryIndex
        $result = Invoke-CheckReturnDeployment $fake
        $expected = @('Stage', 'Stop', 'Backup', 'Install') + @(@('RollbackCopy', 'RollbackPark', 'RollbackRestore') | Select-Object -First $recoveryIndex)
        Assert-Check ("Input at recovery boundary $recoveryIndex prevents the next mutation") ($result.Status -eq 'Pending' -and ($fake.Context.Operations -join ',') -ceq ($expected -join ','))
    }
    $failedStart = New-FakeAdapter -FailOperation 'Start'
    $failedResult = Invoke-CheckReturnDeployment $failedStart
    Assert-Check 'An uncertain start never triggers automatic stop or rollback' ($failedResult.Status -eq 'Failed' -and $failedResult.StartAttempted -and $null -eq $failedResult.Recovery -and $failedStart.Context.Operations[-1] -eq 'Start')
    foreach ($mode in @('ChangedSettings', 'MissingSuccessor', 'Unavailable')) {
        $fake = New-FakeAdapter -FinalObservationMode $mode
        $result = Invoke-CheckReturnDeployment $fake
        Assert-Check ("Final $mode observation cannot report deployed or initiate more mutations") ($result.Status -ne 'Deployed' -and ($fake.Context.Operations -join ',') -ceq ($sequence -join ',') -and $null -eq $result.Recovery)
    }

    $fixture = Join-Path $output 'settings-fixture.json'
    $key = [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
    $json = '{"OverlayDiagnosticsEnabled":true,"WelcomeShown":true,"AccountKey":"fixture-secret-never-in-evidence","SaveFolder":"private-fixture-folder","Custom":{"nested":42}}'
    [IO.File]::WriteAllText($fixture, $json)
    $before = Get-SettingsSnapshot $fixture $key
    $serialized = ConvertTo-Json $before -Depth 10
    Assert-Check 'Settings evidence redacts all private values' (-not $serialized.Contains('fixture-secret-never-in-evidence') -and -not $serialized.Contains('private-fixture-folder'))
    Assert-Check 'Missing hotkey stays missing and effective runtime configuration is not claimed' ($before.CheckReturnHotkey.PersistedKind -eq 'Missing' -and $before.CheckReturnHotkey.EffectiveRuntimeValue -eq 'Not loaded')
    $after = Get-SettingsSnapshot $fixture $key
    $comparison = Compare-CheckReturnSettings $before $after
    Assert-Check 'Unchanged fixture settings retain exact bytes and unrelated fields' ($comparison.WholeFileSha256Equal -and $comparison.UnrelatedFieldsEqual)
    [IO.File]::WriteAllText($fixture, $json.Replace('"nested":42', '"nested":43'))
    $after = Get-SettingsSnapshot $fixture $key
    $comparison = Compare-CheckReturnSettings $before $after
    Assert-Check 'Unrelated nested preference change is detected' (-not $comparison.UnrelatedFieldsEqual -and -not $comparison.WholeFileSha256Equal)
    [IO.File]::WriteAllText($fixture, $json.Replace('"OverlayDiagnosticsEnabled":true', '"OverlayDiagnosticsEnabled":false'))
    $after = Get-SettingsSnapshot $fixture $key
    Assert-Check 'Diagnostics false is detected without repair' (-not (Compare-CheckReturnSettings $before $after).DiagnosticsStillTrue)
    [IO.File]::WriteAllText($fixture, '{"A":1,"A":2}')
    $duplicateRejected = $false
    try { $null = Get-SettingsSnapshot $fixture $key } catch { $duplicateRejected = $true }
    Assert-Check 'Duplicate JSON settings fields are rejected' $duplicateRejected
    [Array]::Clear($key, 0, $key.Length)

    $source = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CheckReturn.Deployment.psm1') -Raw
    Assert-Check 'No recursive delete or global UI/input primitive exists in the deployment module' ($source -notmatch '(?im)\b(Remove-Item|SendInput|SetForegroundWindow|SetWindowPos|ShowWindow|CloseMainWindow|SendMessage|PostMessage)\s*[-(]')
    $report = [ordered]@{
        Status = 'Passed'; Scope = 'Syntax, pure guards, fixture settings, and injected state transitions only.'
        Checks = $checks.ToArray(); Count = $checks.Count; ProductionAdapterInvoked = $false
        NativeMethodsInvoked = $false; LiveStopCopyStartInvoked = $false
        ActualDeployment = 'Not run'; LivePreflight = 'Not run'; NativeAcceptance = 'Pending'
    }
    $report | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $output 'guard-results.json') -Encoding utf8
    $report | Select-Object Status, Count, Scope | ConvertTo-Json
} catch {
    [ordered]@{ Status = 'Failed'; Checks = $checks.ToArray(); Error = $_.Exception.Message; Position = $_.InvocationInfo.PositionMessage; ProductionAdapterInvoked = $false } |
        ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $output 'guard-results.json') -Encoding utf8
    throw
}
