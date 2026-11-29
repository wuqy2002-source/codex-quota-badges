param([switch]$Check)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path ([Runtime.InteropServices.RuntimeEnvironment]::GetRuntimeDirectory()) 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
}
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'The .NET Framework C# compiler is required. Use Windows 10 or 11 with .NET Framework 4.x.'
}

$version = '1.0.0'
$releaseDir = Join-Path $PSScriptRoot 'release'
$stage = Join-Path $releaseDir "CodexQuotaBadges-v$version"
$binary = Join-Path $stage 'CodexQuotaBadges.exe'
$archive = Join-Path $releaseDir "CodexQuotaBadges-v$version-windows.zip"
New-Item -ItemType Directory -Path $stage -Force | Out-Null

& $compiler /nologo /warnaserror+ /target:winexe /platform:anycpu /optimize+ /debug- "/out:$binary" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll (Join-Path $PSScriptRoot 'src\CodexQuotaBadges.cs')
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed with exit code $LASTEXITCODE." }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'docs\QUICKSTART.md') -Destination $stage

if ($Check) {
    $probe = Start-Process -FilePath $binary -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
    if ($probe.ExitCode -ne 0) { throw "Codex quota check failed with exit code $($probe.ExitCode)." }
    Write-Host 'Codex quota check passed. No account details were printed.'
}

$assets = @($binary, (Join-Path $stage 'QUICKSTART.md'))
$license = Join-Path $PSScriptRoot 'LICENSE'
if (Test-Path -LiteralPath $license -PathType Leaf) {
    $packagedLicense = Join-Path $stage 'LICENSE'
    Copy-Item -LiteralPath $license -Destination $packagedLicense
    $assets += $packagedLicense
}
Compress-Archive -LiteralPath $assets -DestinationPath $archive -Force
$sha = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
"$sha  $([IO.Path]::GetFileName($archive))" | Set-Content -LiteralPath (Join-Path $releaseDir 'SHA256SUMS.txt') -Encoding ascii
Write-Host "Release ZIP $archive"
