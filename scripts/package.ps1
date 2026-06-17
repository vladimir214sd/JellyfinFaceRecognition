param(
    [string]$Configuration = "Release",
    [string]$Version = "1.0.0.0"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root "src\Jellyfin.Plugin.FaceRecognition\Jellyfin.Plugin.FaceRecognition.csproj"
$publishDir = Join-Path $root "artifacts\publish"
$zipPath = Join-Path $root ("artifacts\jellyfin-face-recognition_{0}.zip" -f $Version)

if (Test-Path $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

New-Item -ItemType Directory -Force -Path $publishDir | Out-Null
dotnet publish $project -c $Configuration -o $publishDir /p:Version=$Version

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $zipPath) | Out-Null
if (Test-Path $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}

Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath
Write-Host $zipPath

