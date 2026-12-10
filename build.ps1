$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
node --experimental-strip-types core/rules.ts --generate
if ($LASTEXITCODE -ne 0) { throw "TypeScript tests failed" }
dotnet build app/VNIKey.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
$exe = Join-Path $PSScriptRoot "app/bin/Release/net48/VNIKey.exe"
$p = Start-Process -FilePath $exe -ArgumentList "--self-test" -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "C# parity test failed: $($p.ExitCode)" }
$size = (Get-Item $exe).Length
Write-Host "EXE: $size bytes; TypeScript and C# parity tests passed."
if ($size -gt 102400) { throw "EXE exceeds 100 KiB budget" }
Get-FileHash $exe -Algorithm SHA256
