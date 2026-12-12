# This file centralizes Windows script access to backend/appsettings.json so launchers do not duplicate runtime defaults.
function Get-ProjectSettingsDocument {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ProjectRoot
    )

    $appSettingsPath = Join-Path $ProjectRoot "backend\appsettings.json"
    if (-not (Test-Path $appSettingsPath)) {
        throw "Canonical backend configuration was not found: $appSettingsPath"
    }

    try {
        $settings = Get-Content -Path $appSettingsPath -Raw | ConvertFrom-Json
    }
    catch {
        throw "Could not parse canonical backend configuration '$appSettingsPath': $($_.Exception.Message)"
    }

    [pscustomobject]@{
        Settings = $settings
        BackendRoot = Join-Path $ProjectRoot "backend"
    }
}

function Resolve-BackendConfiguredPath {
    param(
        [Parameter(Mandatory = $true)][string]$BackendRoot,
        [Parameter(Mandatory = $true)][string]$ConfiguredPath,
        [Parameter(Mandatory = $true)][string]$Name
    )

    if ([string]::IsNullOrWhiteSpace($ConfiguredPath)) {
        throw "$Name is missing from backend/appsettings.json."
    }

    if ([System.IO.Path]::IsPathRooted($ConfiguredPath)) {
        return [System.IO.Path]::GetFullPath($ConfiguredPath)
    }

    return [System.IO.Path]::GetFullPath((Join-Path $BackendRoot $ConfiguredPath))
}
