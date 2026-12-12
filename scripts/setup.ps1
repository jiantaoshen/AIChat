# Check the Windows toolchain and install the backend and frontend dependencies.
$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
$MinimumDotNetMajor = 10
$RecommendedNodeMajor = 24

function Require-Command {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$InstallHint
    )

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        Write-Host "Missing dependency: $Name" -ForegroundColor Red
        Write-Host $InstallHint -ForegroundColor Yellow
        exit 1
    }
}

function Get-VersionFromText {
    param([string]$Text)

    $match = [regex]::Match($Text, '(\d+)\.(\d+)\.(\d+)')
    if (-not $match.Success) {
        return $null
    }

    return [version]$match.Value
}

Require-Command "dotnet" "Install the latest stable .NET 10 SDK, reopen PowerShell, and run setup again."
Require-Command "node" "Install Node.js 24 LTS or newer, reopen PowerShell, and run setup again."
Require-Command "npm" "npm is normally installed together with Node.js."

$dotnetVersion = Get-VersionFromText (& dotnet --version)
if ($null -eq $dotnetVersion -or $dotnetVersion.Major -lt $MinimumDotNetMajor) {
    throw ".NET 10 SDK or newer is required. Installed: $dotnetVersion"
}
Write-Host ".NET SDK: $dotnetVersion" -ForegroundColor Green

$nodeVersion = Get-VersionFromText ((& node --version).TrimStart('v'))
if ($null -eq $nodeVersion -or $nodeVersion.Major -lt $RecommendedNodeMajor) {
    throw "Node.js 24 LTS or newer is required. Installed: $nodeVersion"
}
Write-Host "Node.js: $nodeVersion" -ForegroundColor Green

$npmVersion = Get-VersionFromText (& npm --version)
Write-Host "npm: $npmVersion" -ForegroundColor Green

$frontendDir = Join-Path $projectRoot "frontend"
$frontendLock = Join-Path $frontendDir "package-lock.json"
$backendDir = Join-Path $projectRoot "backend"
$frontendEnv = Join-Path $frontendDir ".env.local"
$frontendEnvExample = Join-Path $frontendDir ".env.local.example"

if (-not (Test-Path $frontendEnv)) {
    Copy-Item $frontendEnvExample $frontendEnv
}

Write-Host "Restoring .NET 10 backend..." -ForegroundColor Cyan
Push-Location $backendDir
try {
    & dotnet restore
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed." }

    & dotnet build -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }
}
finally {
    Pop-Location
}

Write-Host "Installing pinned Next.js/Tailwind dependencies..." -ForegroundColor Cyan
Push-Location $frontendDir
try {
    if (Test-Path $frontendLock) {
        & npm ci
        if ($LASTEXITCODE -ne 0) { throw "npm ci failed." }
    }
    else {
        Write-Host "package-lock.json is missing. Falling back to npm install..." -ForegroundColor Yellow
        & npm install
        if ($LASTEXITCODE -ne 0) { throw "npm install failed." }
    }

    & npm run typecheck
    if ($LASTEXITCODE -ne 0) { throw "frontend typecheck failed." }

    & npm run lint
    if ($LASTEXITCODE -ne 0) { throw "frontend lint failed." }
}
finally {
    Pop-Location
}

Write-Host ""
Write-Host "Setup complete." -ForegroundColor Green
Write-Host "Run RUN_WINDOWS.cmd to start the MVP."
