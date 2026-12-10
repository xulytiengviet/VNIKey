param([ValidateSet("Win32","x64","ARM64")][string]$Arch="x64")
$ErrorActionPreference="Stop"
Set-Location (Split-Path $PSScriptRoot -Parent)
node --experimental-strip-types core/rules.ts --generate
if($LASTEXITCODE){throw "TS core failed"}
node --experimental-strip-types tsf/generate.ts
if($LASTEXITCODE){throw "TSF generation failed"}
cmake -S tsf -B "tsf/out/$Arch" -A $Arch
if($LASTEXITCODE){throw "Configure failed"}
cmake --build "tsf/out/$Arch" --config Release
if($LASTEXITCODE){throw "Build failed"}
ctest --test-dir "tsf/out/$Arch" -C Release --output-on-failure
if($LASTEXITCODE){throw "Native test failed"}
$dest="tsf/dist/$Arch"
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item "tsf/out/$Arch/Release/VNIKeyTSF.dll" $dest
Copy-Item tsf/install.ps1,tsf/README.md,LICENSE $dest
(Get-FileHash "$dest/VNIKeyTSF.dll" -Algorithm SHA256).Hash | Set-Content "$dest/VNIKeyTSF.dll.sha256"
Write-Host "DLL bytes: $((Get-Item "$dest/VNIKeyTSF.dll").Length)"
