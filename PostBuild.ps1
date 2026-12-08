param(
    [string]$ProjectDir,
    [string]$Configuration
)

# Every build refreshes build\<modId>, ready to copy into the game's Mods folder.
# build-release.ps1 zips that folder for distribution.

$ErrorActionPreference = "Stop"
Set-Location $ProjectDir

$infoJson = Get-Content "info.json" | ConvertFrom-Json
$buildPath = "build\$($infoJson.Id)"

Write-Host "Assembling $($infoJson.Id) v$($infoJson.Version) ($Configuration)..."

if (Test-Path $buildPath) {
    Remove-Item -Path $buildPath -Recurse -Force
}
New-Item -Path $buildPath -ItemType Directory -Force | Out-Null

Copy-Item -Path "BetterSolder\bin\$Configuration\$($infoJson.AssemblyName)" -Destination $buildPath
Copy-Item -Path "info.json" -Destination $buildPath
Write-Host "Mod folder ready: $buildPath"
