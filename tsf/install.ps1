# Explicit administrator action only; no automatic installation or profile activation.
param([switch]$Uninstall,[ValidateSet("x86","x64","ARM64")][string]$Arch)
$ErrorActionPreference="Stop"
if(!$Arch){throw "Specify -Arch x86, x64 or ARM64 matching the DLL."}
$os=[System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
if($Arch -eq "ARM64" -and $os -ne "Arm64"){throw "ARM64 requires ARM64 Windows"}
if($Arch -eq "x64" -and $os -ne "X64"){throw "Use native x64 Windows for x64 package"}
if($os -eq "Arm64" -and $Arch -eq "x86"){throw "Mixed architecture registration on ARM64 is not yet validated"}
$admin=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
if(!$admin.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw "Run PowerShell as administrator"}
$reg=if($Arch -eq "x86" -and [Environment]::Is64BitOperatingSystem){"$env:windir\SysWOW64\regsvr32.exe"}elseif([Environment]::Is64BitOperatingSystem -and ![Environment]::Is64BitProcess){"$env:windir\Sysnative\regsvr32.exe"}else{"$env:windir\System32\regsvr32.exe"}
$root=Join-Path $env:ProgramFiles "VNIKey\TSF\$Arch"
$dll=Join-Path $root "VNIKeyTSF.dll"
if($Uninstall){if(!(Test-Path $dll)){throw "DLL missing"};$argsList="/u /s `"$dll`""}
else{
    $src=Join-Path $PSScriptRoot "VNIKeyTSF.dll"
    $expected=(Get-Content "$src.sha256" -Raw).Trim()
    if((Get-FileHash $src -Algorithm SHA256).Hash -ne $expected){throw "SHA256 mismatch"}
    New-Item -ItemType Directory -Force $root|Out-Null
    Copy-Item $src $dll -ErrorAction Stop
    $argsList="/s `"$dll`""
}
$p=Start-Process $reg -ArgumentList $argsList -Wait -PassThru
if($p.ExitCode){throw "regsvr32 failed: $($p.ExitCode)"}
Write-Host "Done. Select/remove VNIKey via Windows language settings. Sign out if needed."
