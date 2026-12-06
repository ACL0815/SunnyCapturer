$ErrorActionPreference = 'Stop'
$checkout = (Get-Location).Path
$owned = Join-Path $PSScriptRoot 'functional-fixture'
New-Item -ItemType Directory -Path $owned -Force | Out-Null
$original = Join-Path $checkout 'tests/ToolbarProbeFixture/Program.cs'
$text = [IO.File]::ReadAllText($original)
$edits = [Collections.Generic.List[object]]::new()
function Replace-Exact([string]$Name, [string]$Pattern, [string]$Replacement) {
    $matches = [regex]::Matches($script:text, $Pattern, [Text.RegularExpressions.RegexOptions]::Singleline)
    if ($matches.Count -ne 1) { throw "Expected exactly one match for $Name, got $($matches.Count)" }
    $script:edits.Add(@{ name=$Name; removed=$matches[0].Value; replacement=$Replacement })
    $script:text = [regex]::Replace($script:text, $Pattern, [Text.RegularExpressions.MatchEvaluator]{ param($m) $Replacement }, [Text.RegularExpressions.RegexOptions]::Singleline)
}
Replace-Exact 'setup timer' '            long setupStarted = Stopwatch.GetTimestamp\(\);\r?\n' ''
Replace-Exact 'benchmark and repeated reference loops' '            Evidence\["initialHostAndLayoutMs"\].*?            Evidence\["referenceCancellation"\]' @'
            var samples = new List<object>();
            Request reference = BuildReference(overlay, frozen, bounds, toolbarScreen, sceneScreen, handle, samples);
            Evidence["referenceCancellation"]
'@
Replace-Exact 'close timings' '            var closeTimes = new List<double>\(\);.*?            Evidence\["productionAdapter"\]' @'
            var closing = NewOverlay(frozen, bounds, true);
            closing.SetRegion(new(140, 120, width - 280, 250));
            closing.PreviewRoot.Measure(new(width, height));
            closing.PreviewRoot.Arrange(new Rect(0, 0, width, height)); closing.PreviewRoot.UpdateLayout();
            closing.Cancel();
            Require(closing.SummaryWrite!.Wait(3000), "Owned summary writer did not drain.");
            Require(closing.SummaryWrite.Result.Status == RegionOverlay.LogWriteStatus.Suppressed, "Injected summary sink remains isolated.");
            Evidence["productionAdapter"]
'@
Replace-Exact 'large scene benchmark call' '            Evidence\["largeSceneComponent"\] = LargeSceneTimings\(host, bounds\);\r?\n' ''
Replace-Exact 'unused timing variable' '            long start;\r?\n' ''
Replace-Exact 'reference timer result' '        double wall = Stopwatch.GetElapsedTime\(start\).TotalMilliseconds;\r?\n' ''
Replace-Exact 'baseline timer declaration' '        double\? baselineMs = null;\r?\n' ''
Replace-Exact 'baseline timer start' '            start = Stopwatch.GetTimestamp\(\);\r?\n' ''
Replace-Exact 'baseline timer result' '            baselineMs = Stopwatch.GetElapsedTime\(start\).TotalMilliseconds;\r?\n' ''
Replace-Exact 'reference timing output' '        samples.Add\(new \{ costs, maxCallbackMs = costs.Max\(c => c.Milliseconds\), computeMs = costs.Sum\(c => c.Milliseconds\),\r?\n            wallMs = wall, baselineMs, differentRgb, included = result.Included.Count\(v => v != 0\),\r?\n            presentSha256 = Convert.ToHexString\(SHA256.HashData\(result.Present.Bgra.AsSpan\(\)\)\) \}\);' '        samples.Add(new { differentRgb, included = result.Included.Count(v => v != 0) });'
Replace-Exact 'large scene benchmark method' '    private static object LargeSceneTimings\(.*?    private static RegionOverlay NewOverlay' '    private static RegionOverlay NewOverlay'
[IO.File]::WriteAllText((Join-Path $owned 'Program.cs'), $text)
$programPath = Join-Path $owned 'Program.cs'
$targets = @"
<Project>
  <Target Name="VerifierFunctionalFixture" BeforeTargets="CoreCompile" Condition="'`$(MSBuildProjectName)' == 'ToolbarProbeFixture'">
    <ItemGroup>
      <Compile Remove="Program.cs" />
      <Compile Include="$programPath" />
    </ItemGroup>
  </Target>
</Project>
"@
[IO.File]::WriteAllText((Join-Path $owned 'functional.targets'), $targets)
@{ original=$original; originalSha256=(Get-FileHash $original).Hash; functionalSha256=(Get-FileHash $programPath).Hash; edits=$edits; reason='One functional native fixture run without benchmark loops. Public runner, tests and product sources stay frozen. Product diagnostic timestamps remain incidental metadata.' } | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $owned 'adaptation.json')
