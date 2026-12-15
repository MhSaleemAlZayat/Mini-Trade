param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$publishDir = Join-Path $repoRoot "artifacts\publish\$Runtime"
$installerOutDir = Join-Path $repoRoot "artifacts\installer"
$appProj = Join-Path $repoRoot "src\MiniTrade.App\MiniTrade.App.csproj"
$wixProj = Join-Path $repoRoot "installer\MiniTrade.Installer\MiniTrade.Installer.wixproj"

Write-Host "==> Cleaning previous publish output..." -ForegroundColor Cyan
if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }
New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
New-Item -ItemType Directory -Force -Path $installerOutDir | Out-Null

Write-Host "==> Publishing MiniTrade.App ($Configuration, $Runtime, self-contained)..." -ForegroundColor Cyan
dotnet publish $appProj `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:Version=$Version `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $publishDir `
    --disable-build-servers

if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

Write-Host "==> Building MSI installer via WixToolset.Sdk..." -ForegroundColor Cyan
dotnet build $wixProj `
    -c $Configuration `
    "-p:AppVersion=$Version" `
    "-p:PublishDir=$publishDir" `
    --disable-build-servers

if ($LASTEXITCODE -ne 0) { throw "WiX MSI build failed with exit code $LASTEXITCODE" }

$builtMsi = Get-ChildItem -Path (Join-Path $repoRoot "installer\MiniTrade.Installer\bin") -Filter "*.msi" -Recurse |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if (-not $builtMsi) { throw "No .msi file was produced by WiX build." }

$finalMsi = Join-Path $installerOutDir "MiniTrade-$Version-x64.msi"
Copy-Item -Force $builtMsi.FullName $finalMsi

$sizeMb = [Math]::Round((Get-Item $finalMsi).Length / 1MB, 2)
Write-Host "==> MSI created successfully: $finalMsi ($sizeMb MB)" -ForegroundColor Green
