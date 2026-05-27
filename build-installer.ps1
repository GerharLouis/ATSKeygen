# build-installer.ps1
# Builds ATSKeygen and packages it into a single Windows installer EXE.
# Prerequisites:
#   - .NET 10 SDK
#   - Inno Setup 6  https://jrsoftware.org/isinfo.php

$ErrorActionPreference = "Stop"

$ProjectPath  = "$PSScriptRoot\ATSKeygen\ATSKeygen.csproj"
$IssScript    = "$PSScriptRoot\Installer\ATSKeygen.iss"
$InnoCompiler = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
$OutputDir    = "$PSScriptRoot\Installer\Output"

# ── 1. Publish ────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "==> Publishing ATSKeygen (self-contained, single file)..." -ForegroundColor Cyan

dotnet publish $ProjectPath `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:PublishReadyToRun=true `
    -p:EnableCompressionInSingleFile=true `
    -p:PublishDir=bin\publish\

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: dotnet publish failed." -ForegroundColor Red
    exit 1
}

# ── 2. Compile installer ──────────────────────────────────────────────────────
Write-Host ""
Write-Host "==> Compiling installer with Inno Setup..." -ForegroundColor Cyan

if (-not (Test-Path $InnoCompiler)) {
    Write-Host "ERROR: Inno Setup not found at:" -ForegroundColor Red
    Write-Host "  $InnoCompiler" -ForegroundColor Red
    Write-Host "Download from https://jrsoftware.org/isinfo.php and install, then re-run." -ForegroundColor Yellow
    exit 1
}

& $InnoCompiler $IssScript

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Inno Setup compilation failed." -ForegroundColor Red
    exit 1
}

# ── 3. Done ───────────────────────────────────────────────────────────────────
Write-Host ""
Write-Host "==> Installer ready:" -ForegroundColor Green
Get-ChildItem "$OutputDir\*.exe" | ForEach-Object {
    Write-Host "    $($_.FullName)" -ForegroundColor Green
}
