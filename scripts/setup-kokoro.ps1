[CmdletBinding()]
param(
    [ValidateSet("zh", "en", "all")]
    [string]$Language = "all"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot "project-config.ps1")
$document = Get-ProjectSettingsDocument -ProjectRoot $root
$config = $document.Settings.Kokoro
$release = "https://github.com/Lyrcaxis/KokoroSharpBinaries/releases/download/v2.0.0"

$models = @(
    @{ Language = "zh"; Setting = "ChineseModelPath"; Path = $config.ChineseModelPath; Override = $env:Kokoro__ChineseModelPath; Asset = "kokoro-zh.onnx" },
    @{ Language = "en"; Setting = "EnglishModelPath"; Path = $config.EnglishModelPath; Override = $env:Kokoro__EnglishModelPath; Asset = "kokoro.onnx" }
)

foreach ($model in $models) {
    if ($Language -ne "all" -and $model.Language -ne $Language) { continue }

    $target = $model.Path
    if ($model.Override) { $target = $model.Override }
    $target = Resolve-BackendConfiguredPath -BackendRoot $document.BackendRoot -ConfiguredPath $target -Name "Kokoro:$($model.Setting)"
    if (Test-Path -LiteralPath $target -PathType Leaf) {
        Write-Host "Kokoro model already present at $target"
        continue
    }

    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $target))
    $partial = "$target.$([guid]::NewGuid().ToString('N')).tmp"
    try {
        Write-Host "Downloading $($model.Asset) to $target"
        Invoke-WebRequest -UseBasicParsing -Uri "$release/$($model.Asset)" -OutFile $partial -TimeoutSec 900
        Move-Item -LiteralPath $partial -Destination $target
    }
    finally {
        if (Test-Path -LiteralPath $partial) { Remove-Item -LiteralPath $partial }
    }
}
