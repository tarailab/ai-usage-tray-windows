param(
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $repoRoot 'artifacts'
$publish = Join-Path $artifacts 'publish'
$release = Join-Path $artifacts 'release'

if (Test-Path $publish) { Remove-Item -LiteralPath $publish -Recurse -Force }
if (Test-Path $release) { Remove-Item -LiteralPath $release -Recurse -Force }
New-Item -ItemType Directory -Force -Path $publish, $release | Out-Null

dotnet run --project (Join-Path $repoRoot 'tests\AIUsageTray.Tests\AIUsageTray.Tests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Fixture tests failed.' }

dotnet publish (Join-Path $repoRoot 'src\AIUsageTray\AIUsageTray.csproj') `
    -c Release -r $Runtime --self-contained true -o $publish `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

$sourceExe = Join-Path $publish 'AIUsageTray.exe'
$releaseExe = Join-Path $release "AIUsageTray-$Runtime.exe"
Copy-Item -LiteralPath $sourceExe -Destination $releaseExe
$hash = (Get-FileHash -LiteralPath $releaseExe -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $(Split-Path -Leaf $releaseExe)" | Set-Content -LiteralPath "$releaseExe.sha256" -Encoding ascii

Write-Host "Release ready: $releaseExe"
Write-Host "SHA-256: $hash"
