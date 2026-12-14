# Pack a Nexus / Vortex-compatible CheerModReforged zip into dist\
# Layout inside zip: Modules\CheerModReforged\...
param(
    [string]$Version = "",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$modId = "CheerModReforged"
$modDir = Join-Path $root "Modules\$modId"
$subModule = Join-Path $modDir "SubModule.xml"
$csproj = Join-Path $root "src\$modId\$modId.csproj"

if (-not (Test-Path $subModule)) {
    throw "Missing $subModule"
}

if (-not $Version) {
    $m = Select-String -Path $subModule -Pattern 'Version value="v([^"]+)"' | Select-Object -First 1
    if (-not $m) { throw "Could not read version from SubModule.xml" }
    $Version = $m.Matches[0].Groups[1].Value
}

if (-not $SkipBuild) {
    if (-not (Test-Path $csproj)) { throw "Missing $csproj" }
    Write-Host "Building $modId v$Version..."
    dotnet build $csproj -c Release --nologo
    if ($LASTEXITCODE -ne 0) { throw "Build failed" }
}

$dll = Join-Path $modDir "bin\Win64_Shipping_Client\$modId.dll"
if (-not (Test-Path $dll)) {
    throw "Missing $dll — build the project first"
}

$dist = Join-Path $root "dist"
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$zipName = "$modId-v$Version.zip"
$zipPath = Join-Path $dist $zipName
$latestPath = Join-Path $dist "$modId.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
if (Test-Path $latestPath) { Remove-Item $latestPath -Force }

# Staging: Modules/CheerModReforged/... (Nexus / Vortex Bannerlord layout)
$stage = Join-Path $env:TEMP ("cmr_pack_" + [guid]::NewGuid().ToString("N"))
$stageMod = Join-Path $stage "Modules\$modId"
New-Item -ItemType Directory -Force -Path (Split-Path $stageMod) | Out-Null
Copy-Item -Path $modDir -Destination $stageMod -Recurse -Force

# Strip build junk
Get-ChildItem $stageMod -Recurse -Directory -Filter "ShaderCache" -ErrorAction SilentlyContinue |
    Remove-Item -Recurse -Force
Get-ChildItem $stageMod -Recurse -Filter "*.pdb" -File -ErrorAction SilentlyContinue |
    Remove-Item -Force
Get-ChildItem $stageMod -Recurse -Filter "*.dll.bak*" -File -ErrorAction SilentlyContinue |
    Remove-Item -Force
# Remove legacy DLL if still present
$legacyDll = Join-Path $stageMod "bin\Win64_Shipping_Client\Cheer.dll"
if (Test-Path $legacyDll) { Remove-Item $legacyDll -Force }

Compress-Archive -Path (Join-Path $stage "Modules") -DestinationPath $zipPath -CompressionLevel Optimal
Copy-Item $zipPath $latestPath -Force
Remove-Item $stage -Recurse -Force

$info = Get-Item $zipPath
Write-Host "Created: $($info.FullName) ($([math]::Round($info.Length / 1KB, 1)) KB)"
Write-Host "Latest : $latestPath"
Write-Host "Upload / drop $zipName into Vortex."
