# Launch the backend and frontend for Windows development.
$ErrorActionPreference = "Stop"
$projectRoot = Split-Path -Parent $PSScriptRoot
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

function Test-Url {
    param([string]$Url)

    try {
        Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 2 | Out-Null
        return $true
    }
    catch {
        return $false
    }
}

Require-Command "dotnet" "Install the latest stable .NET 10 SDK, then run SETUP_WINDOWS.cmd."
Require-Command "node" "Install Node.js 24 LTS or newer, then run SETUP_WINDOWS.cmd."
Require-Command "npm" "npm is normally installed together with Node.js."

$backendDir = Join-Path $projectRoot "backend"
$frontendDir = Join-Path $projectRoot "frontend"
$frontendEnv = Join-Path $frontendDir ".env.local"
$frontendEnvExample = Join-Path $frontendDir ".env.local.example"
$frontendLock = Join-Path $frontendDir "package-lock.json"

if (-not (Test-Path $frontendEnv)) {
    Copy-Item $frontendEnvExample $frontendEnv
}

if (-not (Test-Path (Join-Path $frontendDir "node_modules"))) {
    Push-Location $frontendDir
    try {
        if (Test-Path $frontendLock) {
            Write-Host "Frontend dependencies are missing. Installing exactly from package-lock.json with npm ci..." -ForegroundColor Yellow
            & npm ci
            if ($LASTEXITCODE -ne 0) { throw "npm ci failed." }
        }
        else {
            Write-Host "package-lock.json is missing. Falling back to npm install..." -ForegroundColor Yellow
            & npm install
            if ($LASTEXITCODE -ne 0) { throw "npm install failed." }
        }
    }
    finally {
        Pop-Location
    }
}

Start-Process -FilePath "powershell.exe" -WorkingDirectory $backendDir -ArgumentList @(
    "-NoExit",
    "-NoProfile",
    "-Command",
    "dotnet run"
) | Out-Null

Start-Process -FilePath "powershell.exe" -WorkingDirectory $frontendDir -ArgumentList @(
    "-NoExit",
    "-NoProfile",
    "-Command",
    "npm run dev"
) | Out-Null

Write-Host ""
Write-Host "Starting local Qwen avatar..." -ForegroundColor Green
Write-Host "Backend:  http://localhost:5191"
Write-Host "Frontend: http://localhost:3000"

for ($attempt = 0; $attempt -lt 60; $attempt++) {
    Start-Sleep -Seconds 1
    if (Test-Url "http://localhost:3000") {
        Start-Process "http://localhost:3000"
        exit 0
    }
}

Write-Host "Frontend did not become reachable automatically. Check the two console windows, then open http://localhost:3000 manually." -ForegroundColor Yellow
