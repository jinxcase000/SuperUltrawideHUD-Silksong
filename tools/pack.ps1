# Builds the mod and makes the Thunderstore zip in dist\.
# Usage (PowerShell 7, from the repo root):  .\tools\pack.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
dotnet build "$root\src\SuperUltrawideHUD.csproj" -c Release
$manifest = Get-Content "$root\thunderstore\manifest.json" -Raw | ConvertFrom-Json
$stage = Join-Path $root "dist\stage"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory $stage | Out-Null
Copy-Item "$root\thunderstore\manifest.json", "$root\thunderstore\icon.png", "$root\README.md", "$root\CHANGELOG.md", "$root\LICENSE" $stage
Copy-Item "$root\src\bin\Release\netstandard2.1\SuperUltrawideHUD.dll" $stage
$zip = Join-Path $root "dist\jinxcase000-SuperUltrawideHUD-$($manifest.version_number).zip"
Remove-Item $zip -ErrorAction SilentlyContinue
Compress-Archive -Path "$stage\*" -DestinationPath $zip
Write-Host "Package: $zip"
