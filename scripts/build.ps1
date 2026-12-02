param(
    [Parameter(Mandatory = $true)][string]$GamePath,
    [string]$BepInExPath,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $BepInExPath) { $BepInExPath = Join-Path $GamePath 'BepInEx' }
foreach ($required in @(
    (Join-Path $GamePath 'Against the Storm_Data\Managed\Assembly-CSharp.dll'),
    (Join-Path $BepInExPath 'core\BepInEx.dll'),
    (Join-Path $BepInExPath 'core\0Harmony.dll')
)) {
    if (-not (Test-Path -LiteralPath $required)) { throw "Required build reference missing: $required" }
}
$project = Join-Path $repoRoot 'src\ServiceOverhaul\ServiceOverhaul.csproj'
& dotnet build $project -c Release --nologo "-p:GamePath=$GamePath" "-p:BepInExPath=$BepInExPath"
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
if ($Package) {
    $stage = Join-Path $repoRoot 'dist\package'
    $pluginDir = Join-Path $stage 'BepInEx\plugins\ServiceOverhaul'
    New-Item -ItemType Directory -Path $pluginDir -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $repoRoot 'src\ServiceOverhaul\bin\Release\net472\Reman.ServiceOverhaul.dll') -Destination $pluginDir -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot 'README.md'), (Join-Path $repoRoot 'CHANGELOG.md'), (Join-Path $repoRoot 'TESTING.md') -Destination $stage -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot 'icon.png') -Destination $stage -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot 'manifest.json') -Destination $stage -Force
    Copy-Item -LiteralPath (Join-Path $repoRoot 'THUNDERSTORE_README.md') -Destination (Join-Path $stage 'README.md') -Force
    $zip = Join-Path $repoRoot 'dist\StrongerServiceBuildings-1.0.0.zip'
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
    Write-Output "Release package: $zip"
}


