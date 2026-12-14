param(
    [string]$Configuration = "Release",
    [string]$OutputDir = ""
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $projectRoot "ArmyCompositionRebalance.csproj"

[xml]$proj = Get-Content $csproj
$version = $proj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
$moduleId = $proj.Project.PropertyGroup.ModuleId | Where-Object { $_ } | Select-Object -First 1
$gameFolder = ($proj.Project.PropertyGroup.GameFolder | Where-Object { $_ } | Select-Object -First 1) -replace '&amp;', '&'

if (-not $OutputDir) {
    $OutputDir = Join-Path $projectRoot "dist"
}

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

Write-Host "Building $moduleId v$version ($Configuration)..."
dotnet build $csproj -c $Configuration -p:GameFolder="$gameFolder"
if ($LASTEXITCODE -ne 0) {
    throw "Build failed"
}

$moduleSource = Join-Path $gameFolder "Modules\$moduleId"
if (-not (Test-Path $moduleSource)) {
    throw "Module folder not found after build: $moduleSource"
}

$staging = Join-Path $OutputDir "_staging"
if (Test-Path $staging) {
    Remove-Item $staging -Recurse -Force
}
$stagingModule = Join-Path $staging $moduleId
New-Item -ItemType Directory -Force -Path $stagingModule | Out-Null
Copy-Item -Path (Join-Path $moduleSource "*") -Destination $stagingModule -Recurse -Force

# Nexus / Vortex: ship only runtime files (no pdb / Vortex junk)
Get-ChildItem $stagingModule -Recurse -Filter "*.pdb" -File -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem $stagingModule -Recurse -Filter "*.vortex_backup" -File -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem $stagingModule -Recurse -Filter "*.vortex_backup" -Force -ErrorAction SilentlyContinue | Remove-Item -Force

# Verify loader version (Vortex reads SubModule.xml)
$sub = Join-Path $stagingModule "SubModule.xml"
$subXml = [xml](Get-Content $sub)
$loadedVersion = $subXml.Module.Version.value
Write-Host "SubModule Version: $loadedVersion"
if ($loadedVersion -ne "v$version") {
    throw "Unexpected SubModule version '$loadedVersion' (expected v$version)"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem

# Nexus-friendly name (folder ArmyCompositionRebalance inside)
$nexusZip = Join-Path $OutputDir "${moduleId}.zip"
if (Test-Path $nexusZip) { Remove-Item $nexusZip -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory($staging, $nexusZip)

$versionedZip = Join-Path $OutputDir "${moduleId}_v${version}.zip"
if (Test-Path $versionedZip) { Remove-Item $versionedZip -Force }
Copy-Item $nexusZip $versionedZip

Remove-Item $staging -Recurse -Force

Write-Host "Nexus/Vortex zip: $nexusZip"
Write-Host "Versioned copy : $versionedZip"
