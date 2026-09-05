<#
.SYNOPSIS
    Build and packaging automation script for Vikrant Screen Recorder.
.DESCRIPTION
    Builds the Release solution, publishes the standalone application,
    creates the portable ZIP package, and compiles the Inno Setup installer.
#>

param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host " Vikrant Screen Recorder - Full Production Build & Package" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

# 1. Check Dotnet SDK
$dotnetCmd = "dotnet"
if (Test-Path "C:\Users\soulc\.dotnet\dotnet.exe") {
    $dotnetCmd = "C:\Users\soulc\.dotnet\dotnet.exe"
}
Write-Host "[1/5] Using .NET SDK: $($(& $dotnetCmd --version))" -ForegroundColor Green

# 2. Build Release Project
$projectPath = Join-Path $ScriptDir "src\VikrantScreenRecorder\VikrantScreenRecorder.csproj"
Write-Host "[2/5] Compiling $Configuration build..." -ForegroundColor Green
& $dotnetCmd build $projectPath -c $Configuration

# 3. Publish
$publishDir = Join-Path $ScriptDir "publish"
Write-Host "[3/5] Publishing application to $publishDir..." -ForegroundColor Green
& $dotnetCmd publish $projectPath -c $Configuration -r win-x64 --self-contained false -o $publishDir

# Copy icons and resources
$icoSrc = Join-Path $ScriptDir "src\VikrantScreenRecorder\Resources\app.ico"
$icoDst = Join-Path $publishDir "Resources\app.ico"
Copy-Item $icoSrc $icoDst -Force

# 4. Create Portable ZIP
$distDir = Join-Path $ScriptDir "dist"
New-Item -ItemType Directory -Path $distDir -Force | Out-Null

$zipPath = Join-Path $distDir "VikrantScreenRecorder_v1.0.0_Portable.zip"
Write-Host "[4/5] Packaging portable distribution: $zipPath..." -ForegroundColor Green
Compress-Archive -Path "$publishDir\*" -DestinationPath $zipPath -Force

# 5. Compile Inno Setup Installer
$isccPath = "$env:USERPROFILE\innosetup\ISCC.exe"
if (Test-Path $isccPath) {
    Write-Host "[5/5] Compiling Inno Setup installer..." -ForegroundColor Green
    $issScript = Join-Path $ScriptDir "installer\VikrantScreenRecorder.iss"
    & $isccPath $issScript
} else {
    Write-Host "[5/5] Inno Setup compiler not found at $isccPath. Skipping installer compile." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "============================================================" -ForegroundColor Cyan
Write-Host " Build & Packaging Complete!" -ForegroundColor Green
Write-Host " Artifacts created in ${distDir}:" -ForegroundColor Green
Get-ChildItem $distDir | ForEach-Object {
    $hash = (Get-FileHash $_.FullName -Algorithm SHA256).Hash
    Write-Host "  - $($_.Name) ($([Math]::Round($_.Length / 1MB, 2)) MB)" -ForegroundColor White
    Write-Host "    SHA256: $hash" -ForegroundColor DarkGray
}
Write-Host "============================================================" -ForegroundColor Cyan

