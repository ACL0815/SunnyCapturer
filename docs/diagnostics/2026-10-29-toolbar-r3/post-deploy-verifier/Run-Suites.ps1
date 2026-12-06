#Requires -Version 7.5
$ErrorActionPreference='Stop'
$root='C:\Users\Axel_desktop\.t3\projects\kapture'
$artifact=Join-Path $root ('artifacts\post-deploy-verifier-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss')+'-'+[guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $artifact
$temp=Join-Path $artifact 'temp'
$logs=Join-Path $artifact 'diagnostic-logs'
$out=Join-Path $artifact 'self-test'
$null=New-Item -ItemType Directory -Path $temp,$logs
$exe=Join-Path $root 'artifacts\KairosCapture-win-x64\KairosCapture.exe'
$info=[Diagnostics.ProcessStartInfo]::new($exe)
$info.UseShellExecute=$false
$info.CreateNoWindow=$true
$info.WorkingDirectory=Split-Path -Parent $exe
$info.ArgumentList.Add('--self-test');$info.ArgumentList.Add($out)
$info.Environment['KAIROS_DIAGNOSTIC_LOG_DIRECTORY']=$logs
$info.Environment['TEMP']=$temp;$info.Environment['TMP']=$temp
$info.RedirectStandardOutput=$true;$info.RedirectStandardError=$true
$started=[DateTime]::UtcNow
$p=[Diagnostics.Process]::Start($info)
$so=$p.StandardOutput.ReadToEndAsync();$se=$p.StandardError.ReadToEndAsync()
if(-not $p.WaitForExit(120000)){throw 'Diagnostic self-test did not finish within 120 seconds. No normal instance has been touched.'}
[IO.File]::WriteAllText((Join-Path $artifact 'stdout.log'),$so.GetAwaiter().GetResult())
[IO.File]::WriteAllText((Join-Path $artifact 'stderr.log'),$se.GetAwaiter().GetResult())
$result=Get-Content -LiteralPath (Join-Path $out 'self-test.json') -Raw | ConvertFrom-Json -AsHashtable -DateKind String
$receipt=[ordered]@{exe=$exe;arguments=@('--self-test',$out);cwd=$info.WorkingDirectory;exeSha256=(Get-FileHash -LiteralPath $exe).Hash;dllSha256=(Get-FileHash -LiteralPath (Join-Path $info.WorkingDirectory 'KairosCapture.dll')).Hash;pid=$p.Id;startUtc=$started.ToString('O');endUtc=[DateTime]::UtcNow.ToString('O');exit=$p.ExitCode;environment=@{KAIROS_DIAGNOSTIC_LOG_DIRECTORY=$logs;TEMP=$temp;TMP=$temp};artifact=$artifact;result=$result;normalProcessesAfter=@(Get-CimInstance Win32_Process -Filter "Name='KairosCapture.exe'" | Select-Object ProcessId,ExecutablePath,CreationDate,CommandLine);scope='Temporary diagnostics only. No Tray/P2/real-overlay evidence.'}
$receipt | ConvertTo-Json -Depth 30 | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'suite-run.json') -Encoding utf8
$receipt | ConvertTo-Json -Depth 10
if($p.ExitCode -ne 0 -or -not $result.passed){throw 'Self-test failed.'}
