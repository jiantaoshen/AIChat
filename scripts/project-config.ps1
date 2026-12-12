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
        AppSettingsPath = $appSettingsPath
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

function Get-ProjectOllamaConfig {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory = $true)][string]$ProjectRoot
    )

    $document = Get-ProjectSettingsDocument -ProjectRoot $ProjectRoot
    $model = [string]$document.Settings.Ollama.Model
    $baseUrl = [string]$document.Settings.Ollama.BaseUrl

    # Match ASP.NET Core's standard environment-variable override naming for the
    # values Windows scripts need. appsettings.json remains the committed default.
    if (-not [string]::IsNullOrWhiteSpace($env:Ollama__Model)) {
        $model = $env:Ollama__Model
    }
    if (-not [string]::IsNullOrWhiteSpace($env:Ollama__BaseUrl)) {
        $baseUrl = $env:Ollama__BaseUrl
    }

    if ([string]::IsNullOrWhiteSpace($model)) {
        throw "Ollama:Model is missing from backend/appsettings.json. Configure it there instead of adding a model default to a script."
    }
    if ([string]::IsNullOrWhiteSpace($baseUrl)) {
        throw "Ollama:BaseUrl is missing from backend/appsettings.json."
    }

    try {
        $uri = [uri]$baseUrl
        if (-not $uri.IsAbsoluteUri) {
            throw "not absolute"
        }
    }
    catch {
        throw "Ollama:BaseUrl must be an absolute URI. Configured value: '$baseUrl'"
    }

    [pscustomobject]@{
        Model = $model.Trim()
        BaseUrl = $baseUrl.TrimEnd('/')
        AppSettingsPath = $document.AppSettingsPath
    }
}
