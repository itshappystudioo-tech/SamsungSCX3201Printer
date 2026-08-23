# Samsung SCX-3201 Printer Controller — One-Click Build Script
# Run this on Windows with .NET 6+ SDK installed

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Samsung SCX-3201 Printer Controller" -ForegroundColor Cyan
Write-Host "Build Script v1.0" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check if dotnet is installed
$dotnetVersion = dotnet --version 2>$null
if (-not $dotnetVersion) {
    Write-Host "ERROR: .NET SDK is not installed!" -ForegroundColor Red
    Write-Host "Please download and install .NET 6.0 SDK from:" -ForegroundColor Yellow
    Write-Host "https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Press any key to exit..."
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 1
}

Write-Host ".NET SDK found: $dotnetVersion" -ForegroundColor Green
Write-Host ""

# Get script directory
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectDir = Join-Path $scriptDir "SamsungSCX3201Printer"

if (-not (Test-Path $projectDir)) {
    Write-Host "ERROR: Project folder not found at: $projectDir" -ForegroundColor Red
    Write-Host "Make sure this script is in the same folder as the SamsungSCX3201Printer project." -ForegroundColor Yellow
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host "Project found: $projectDir" -ForegroundColor Green
Write-Host ""

# Step 1: Restore packages
Write-Host "Step 1/4: Restoring NuGet packages..." -ForegroundColor Cyan
cd $projectDir
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Package restore failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "Packages restored successfully!" -ForegroundColor Green
Write-Host ""

# Step 2: Build
Write-Host "Step 2/4: Building project..." -ForegroundColor Cyan
dotnet build --configuration Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Build failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "Build successful!" -ForegroundColor Green
Write-Host ""

# Step 3: Publish single EXE
Write-Host "Step 3/4: Publishing single-file EXE..." -ForegroundColor Cyan
$outputDir = Join-Path $scriptDir "Publish"
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $outputDir
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Publish failed!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}
Write-Host "Publish successful!" -ForegroundColor Green
Write-Host ""

# Step 4: Run
Write-Host "Step 4/4: Starting application..." -ForegroundColor Cyan
$exePath = Join-Path $outputDir "SamsungSCX3201Printer.exe"
if (Test-Path $exePath) {
    Write-Host "EXE created: $exePath" -ForegroundColor Green
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "BUILD COMPLETE!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Your single EXE is at:" -ForegroundColor White
    Write-Host "  $exePath" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Starting now..." -ForegroundColor Cyan
    Start-Process $exePath
} else {
    Write-Host "ERROR: EXE not found after publish!" -ForegroundColor Red
    Read-Host "Press Enter to exit"
    exit 1
}

Write-Host ""
Write-Host "Press any key to close this window..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
