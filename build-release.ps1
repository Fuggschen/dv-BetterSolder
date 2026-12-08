# Builds the Release DLL and zips the mod folder into dist\<Id>_<Version>.zip, with the files at the archive root.
# Upload that zip to a GitHub release tagged v<Version> and to Nexus.

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

$infoJson = Get-Content -Raw "info.json" | ConvertFrom-Json
$modId = $infoJson.Id
$version = $infoJson.Version

# repository.json is what the mod manager reads for updates; a release it does not list is never offered.
$repository = Get-Content -Raw "repository.json" | ConvertFrom-Json
$listed = $repository.Releases | Where-Object { $_.Id -eq $modId -and $_.Version -eq $version }
if (-not $listed) {
    throw "repository.json has no release for $modId $version. Add it before building the release."
}
$zipName = "${modId}_${version}.zip"
if (-not $listed.DownloadUrl.EndsWith("/v$version/$zipName")) {
    throw "repository.json DownloadUrl for $version does not point at v$version/$zipName."
}

dotnet build "BetterSolder\BetterSolder.csproj" -c Release
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$distPath = "dist"
New-Item -Path $distPath -ItemType Directory -Force | Out-Null
$zipPath = Join-Path $distPath $zipName
if (Test-Path $zipPath) {
    Remove-Item -Path $zipPath -Force
}

Compress-Archive -Path "build\$modId\*" -DestinationPath $zipPath
Write-Host "Release ready: $zipPath"
