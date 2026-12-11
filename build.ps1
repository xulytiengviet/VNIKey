param([ValidateSet("x86","x64","ARM64")][string]$Arch="x64")
$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
node --experimental-strip-types core/rules.ts --generate
if ($LASTEXITCODE -ne 0) { throw "TypeScript tests failed" }
$tfm = if ($Arch -eq "ARM64") {"net481"} else {"net48"}
dotnet build app/VNIKey.csproj -c Release "-p:PlatformTarget=$Arch" "-p:TargetFramework=$tfm"
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
$exe = Join-Path $PSScriptRoot "app/bin/Release/$tfm/VNIKey.exe"
$p = Start-Process -FilePath $exe -ArgumentList "--self-test" -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "C# parity test failed: $($p.ExitCode)" }
$size = (Get-Item $exe).Length
if ($size -gt 102400) { throw "EXE exceeds 100 KiB budget" }
New-Item -ItemType Directory -Force dist, dist/assistant | Out-Null
New-Item -ItemType Directory -Force dist/browser/visub | Out-Null
Copy-Item browser/visub/* dist/browser/visub -Recurse -Force
if ((Get-FileHash browser/engine.js).Hash -ne (Get-FileHash browser/visub/vni-engine.js).Hash) { throw 'VNI browser core drift' }
node --test browser/visub/tests/core.test.cjs browser/visub/tests/deepseek.test.cjs browser/visub/tests/studio.test.cjs
if ($LASTEXITCODE -ne 0) { throw "ViSub tests failed" }
Get-ChildItem browser/visub/*.js | ForEach-Object { node --check $_.FullName; if ($LASTEXITCODE -ne 0) { throw "ViSub syntax failed" } }
Copy-Item assistant/local_worker.py dist/assistant/local_worker.py -Force
$name = "VNIKey-$($Arch.ToLowerInvariant()).exe"
Copy-Item $exe "dist/$name" -Force
(Get-FileHash "dist/$name" -Algorithm SHA256).Hash | Set-Content "dist/$name.sha256"
Write-Host "$name : $size bytes; parity passed"
