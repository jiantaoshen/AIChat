[CmdletBinding()]
param([string]$SourceGguf)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "project-config.ps1")
$document = Get-ProjectSettingsDocument -ProjectRoot $root
$configuredPath = $document.Settings.LLamaSharp.ModelPath
if ($env:LLamaSharp__ModelPath) { $configuredPath = $env:LLamaSharp__ModelPath }
$target = Resolve-BackendConfiguredPath -BackendRoot $document.BackendRoot -ConfiguredPath $configuredPath -Name "LLamaSharp:ModelPath"

if (Test-Path -LiteralPath $target -PathType Leaf) {
    Write-Host "GGUF model already present at $target"
    return
}

if (-not $SourceGguf -or -not (Test-Path -LiteralPath $SourceGguf -PathType Leaf)) {
    throw "Specify an existing GGUF file with -SourceGguf. See WINDOWS_SETUP.md for the model download."
}

$stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $SourceGguf).Path)
try {
    $header = New-Object byte[] 4
    if ($stream.Read($header, 0, 4) -ne 4 -or [Text.Encoding]::ASCII.GetString($header) -ne "GGUF") {
        throw "The input file does not have a GGUF header."
    }
}
finally { $stream.Dispose() }

[void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
$partial = "$target.$([guid]::NewGuid().ToString('N')).tmp"
try {
    Copy-Item -LiteralPath $SourceGguf -Destination $partial
    Move-Item -LiteralPath $partial -Destination $target
    Write-Host "Installed GGUF model at $target"
}
finally {
    if (Test-Path -LiteralPath $partial) { Remove-Item -LiteralPath $partial }
}
