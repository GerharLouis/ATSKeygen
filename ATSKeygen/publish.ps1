# ============================================================
# ATSKeygen — Release Publish Script
# 1. Build in Release  → triggers Obfuscar automatically
# 2. Publish --no-build → packs the already-obfuscated assembly
#    into a single-file exe without rebuilding from source.
# ============================================================

$projectDir  = $PSScriptRoot
$projectFile = Join-Path $projectDir "ATSKeygen.csproj"
$publishDir  = Join-Path $projectDir "bin\publish"

Write-Host "=== Step 1: Release Build (Obfuscar runs automatically) ===" -ForegroundColor Cyan
dotnet build $projectFile -c Release
if ($LASTEXITCODE -ne 0) { Write-Error "Build failed."; exit 1 }

Write-Host ""
Write-Host "=== Step 2: Publish (no rebuild — using obfuscated output) ===" -ForegroundColor Cyan
dotnet publish $projectFile -c Release --no-build /p:PublishProfile=WinRelease
if ($LASTEXITCODE -ne 0) { Write-Error "Publish failed."; exit 1 }

Write-Host ""
Write-Host "=== Done ===" -ForegroundColor Green
Write-Host "Output: $publishDir" -ForegroundColor Green
Write-Host "Symbol map for crash lookup: $projectDir\obfuscar_mapping.xml" -ForegroundColor Yellow
