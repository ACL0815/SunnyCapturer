$ErrorActionPreference = 'Stop'
[IO.File]::WriteAllText($env:TOOLBAR_ARGV_RESULT, (ConvertTo-Json -InputObject @($args) -Compress))
[Console]::Out.Write(('o' * 262144))
[Console]::Error.Write(('e' * 262144))
if ($env:TOOLBAR_ARGV_ENV -ne 'inherited environment with spaces') { exit 7 }
exit 0
