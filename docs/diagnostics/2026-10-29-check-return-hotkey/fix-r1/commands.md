# Exact verification commands and exits

All commands ran in the isolated worktree. The launcher used cmd.exe with login=false and windowsHide=true for each child. TMP, TEMP, CLI home and package cache point inside artifacts. The launcher removed inherited KAIROS_DIAGNOSTIC_LOG_DIRECTORY. The product aliases and fixture selected their own output logs.

The final required commands used this process environment.

```text
set DOTNET_ROOT=C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet
set DOTNET_CLI_HOME=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\artifacts\dotnet-home
set NUGET_PACKAGES=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\artifacts\nuget-packages
set TMP=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\artifacts\tmp
set TEMP=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\artifacts\tmp
set DOTNET_CLI_TELEMETRY_OPTOUT=1
set DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
set DOTNET_GENERATE_ASPNET_CERTIFICATE=false
set DOTNET_NOLOGO=1
set KAIROS_DIAGNOSTIC_LOG_DIRECTORY=
```

## build-product

```text
dotnet build src/KairosCapture/KairosCapture.csproj -c Release -warnaserror --nologo
```

Exit 2147516571. Started 2026-10-29T16:24:01.021Z. Finished 2026-10-29T16:24:01.085Z.

## build-product-sdk10

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:24:48.245Z. Finished 2026-10-29T16:25:04.518Z.

## build-return-fixture

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build tests/CheckReturnFixture/CheckReturnFixture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:26:30.555Z. Finished 2026-10-29T16:26:48.694Z.

## return-fixture-safe-initial

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe tests/CheckReturnFixture/bin/Release/net10.0-windows/win-x64/CheckReturnFixture.dll --safe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/fixture-safe-initial
```

Exit 0. Started 2026-10-29T16:27:27.810Z. Finished 2026-10-29T16:27:30.486Z.

## self-test-safe-initial

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe src/KairosCapture/bin/Release/net10.0-windows/win-x64/KairosCapture.dll --self-test-safe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/safe-initial
```

Exit 0. Started 2026-10-29T16:25:33.842Z. Finished 2026-10-29T16:27:33.615Z.

## build-return-fixture-final

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build tests/CheckReturnFixture/CheckReturnFixture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:29:05.611Z. Finished 2026-10-29T16:29:14.158Z.

## return-fixture-safe-final

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe tests/CheckReturnFixture/bin/Release/net10.0-windows/win-x64/CheckReturnFixture.dll --safe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/fixture-safe
```

Exit 0. Started 2026-10-29T16:29:19.427Z. Finished 2026-10-29T16:29:22.357Z.

## build-product-final

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:31:19.694Z. Finished 2026-10-29T16:31:29.449Z.

## build-return-fixture-release

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build tests/CheckReturnFixture/CheckReturnFixture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:32:17.124Z. Finished 2026-10-29T16:32:19.916Z.

## publish-ready

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe publish src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=embedded -warnaserror --nologo -o artifacts/check-return-ready
```

Exit 0. Started 2026-10-29T16:33:03.587Z. Finished 2026-10-29T16:34:22.926Z.

## build-restart-fixture

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build tests/RestartProcessFixture/RestartProcessFixture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:34:29.248Z. Finished 2026-10-29T16:34:34.214Z.

## build-product-release

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:34:48.574Z. Finished 2026-10-29T16:34:54.547Z.

## build-return-fixture-final-source

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe build tests/CheckReturnFixture/CheckReturnFixture.csproj -c Release -r win-x64 --self-contained false -warnaserror --nologo
```

Exit 0. Started 2026-10-29T16:35:02.322Z. Finished 2026-10-29T16:35:05.475Z.

## restart-fixture

```text
tests/RestartProcessFixture/bin/Release/net10.0-windows/win-x64/KairosCapture.exe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/restart
```

Exit 0. Started 2026-10-29T16:35:02.336Z. Finished 2026-10-29T16:35:05.831Z.

## return-fixture-safe

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe tests/CheckReturnFixture/bin/Release/net10.0-windows/win-x64/CheckReturnFixture.dll --safe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/fixture-safe-source
```

Exit 0. Started 2026-10-29T16:35:11.155Z. Finished 2026-10-29T16:35:14.416Z.

## publish-ready-final

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe publish src/KairosCapture/KairosCapture.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=embedded -warnaserror --nologo -o artifacts/check-return-ready
```

Exit 0. Started 2026-10-29T16:35:11.186Z. Finished 2026-10-29T16:35:21.819Z.

## ready-self-test

```text
artifacts/check-return-ready/KairosCapture.exe --self-test docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/ready-self-test
```

Exit 0. Started 2026-10-29T16:35:51.736Z. Finished 2026-10-29T16:37:37.331Z.

## sdk-version

```text
C:/Users/Axel_desktop/.t3/projects/clockify/.dotnet/dotnet.exe --version
```

Exit 0. Started 2026-10-29T16:39:01.850Z. Finished 2026-10-29T16:39:02.726Z.

## ready-self-check

```text
artifacts/check-return-ready/KairosCapture.exe --self-check docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/ready-self-check
```

Exit 0. Started 2026-10-29T16:39:19.725Z. Finished 2026-10-29T16:41:06.135Z.

## ready-self-test-safe

```text
artifacts/check-return-ready/KairosCapture.exe --self-test-safe docs/diagnostics/2026-10-29-check-return-hotkey/fix-r1/ready-self-test-safe
```

Exit 0. Started 2026-10-29T16:41:17.565Z. Finished 2026-10-29T16:43:08.591Z.

## Source patch replay

Each command below exited 0. Both write-tree calls returned `68aea153800a7fba929d149e2a8613c7d422b798`. The actual index hash remained `2c62534ef2b6bd51e2d178805d4bfb4138756c214f641144d51cd196440d3706`.

```text
set GIT_INDEX_FILE=C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\artifacts\fix-r1-final.index
set GIT_OPTIONAL_LOCKS=0
git read-tree 627f9e6165c589c5c49996d816806c66a35fddee
git apply --cached --check C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\docs\diagnostics\2026-10-29-check-return-hotkey\fix-r1\total-source.patch
git apply --cached C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\docs\diagnostics\2026-10-29-check-return-hotkey\fix-r1\total-source.patch
git write-tree
git read-tree 5a6f5fea3b9637971319ea3a3a56e3eca21a97fe
git apply --cached --check C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\docs\diagnostics\2026-10-29-check-return-hotkey\fix-r1\fix-r1.patch
git apply --cached C:\Users\Axel_desktop\.t3\worktrees\kapture\t3-f10717b4\docs\diagnostics\2026-10-29-check-return-hotkey\fix-r1\fix-r1.patch
git write-tree
```

git diff --check also exited 0 after documentation was written.

The initial system dotnet lookup failed because it only exposed SDK 3.1.426. Windows reports that status as unsigned 2147516571, or signed -2147450725. All required final commands above passed.
