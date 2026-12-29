param(
    [ValidateSet('all', '1.1.0', '2.0.0')]
    [string]$Version = 'all',
    [switch]$Check
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
}
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework C# compiler is required. Use Windows 10 or 11 with .NET Framework 4.x.'
}

$releaseRoot = Join-Path $PSScriptRoot 'release'
$manifest = Join-Path $PSScriptRoot 'src\app.manifest'
$source = Join-Path $PSScriptRoot 'src\CodexQuotaBadges.cs'
$license = Join-Path $PSScriptRoot 'LICENSE'
$editions = if ($Version -eq 'all') { @('1.1.0', '2.0.0') } else { @($Version) }
foreach ($edition in $editions) {
    $releaseDir = Join-Path $releaseRoot "v$edition"
    $stage = Join-Path $releaseRoot "CodexQuotaBadges-v$edition"
    $binary = Join-Path $stage 'CodexQuotaBadges.exe'
    $archive = Join-Path $releaseDir "CodexQuotaBadges-v$edition-windows.zip"
    New-Item -ItemType Directory -Path $stage, $releaseDir -Force | Out-Null

    $define = @()
    $icon = Join-Path $PSScriptRoot 'assets\quota.ico'
    $guide = 'QUICKSTART.md'
    if ($edition -eq '2.0.0') {
        $define = @('/define:STACKED_EDITION')
        $guide = 'QUICKSTART-STACKED.md'
    }
    $versionedManifest = Join-Path $stage 'app.manifest'
    (Get-Content -LiteralPath $manifest -Raw).Replace('version="1.0.0.0"', ('version="' + $edition + '.0"')) |
        Set-Content -LiteralPath $versionedManifest -Encoding UTF8
    & $compiler /nologo /warnaserror+ /target:winexe /platform:anycpu /optimize+ /debug- "/win32icon:$icon" "/out:$binary" "/win32manifest:$versionedManifest" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll @define $source
    if ($LASTEXITCODE -ne 0) { throw "v$edition compilation failed with exit code $LASTEXITCODE." }
    $packagedGuide = Join-Path $stage 'QUICKSTART.md'
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "docs\$guide") -Destination $packagedGuide

    if ($Check) {
        $probe = Start-Process -FilePath $binary -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
        if ($probe.ExitCode -ne 0) { throw "v$edition quota check failed with exit code $($probe.ExitCode)." }
        Write-Host "v$edition quota check passed. No account details were printed."
    }

    $assets = @($binary, $packagedGuide)
    if (Test-Path -LiteralPath $license -PathType Leaf) {
        $packagedLicense = Join-Path $stage 'LICENSE'
        Copy-Item -LiteralPath $license -Destination $packagedLicense
        $assets += $packagedLicense
    }
    Compress-Archive -LiteralPath $assets -DestinationPath $archive -Force
    $sha = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    "$sha  $([IO.Path]::GetFileName($archive))" | Set-Content -LiteralPath (Join-Path $releaseDir 'SHA256SUMS.txt') -Encoding ascii
    Write-Host "Release ZIP $archive"
}
