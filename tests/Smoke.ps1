param([ValidateSet('1.1.0','2.0.0')][string]$Version = '2.0.0')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dir = Join-Path (Split-Path $PSScriptRoot) "release\v$Version"
$name = "CodexQuotaBadges-v$Version-windows.zip"
$zip = Join-Path $dir $name
$expected = (Get-Content -LiteralPath (Join-Path $dir 'SHA256SUMS.txt') -Raw).Trim()
if ($expected -ne "$((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash)  $name") { throw 'Checksum mismatch' }
$temp = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $files = @($archive.Entries | ForEach-Object { $_.FullName })
        if ($files -notcontains 'CodexQuotaBadges.exe' -or $files -notcontains 'QUICKSTART.md') { throw 'Missing release file' }
        foreach ($file in $files) {
            if ($file -notin @('CodexQuotaBadges.exe','QUICKSTART.md','LICENSE')) { throw 'Unexpected file' }
        }
    } finally { $archive.Dispose() }
    Expand-Archive -LiteralPath $zip -DestinationPath $temp
    $exe = Join-Path $temp 'CodexQuotaBadges.exe'
    if ((Get-Item -LiteralPath $exe).VersionInfo.FileVersion -ne "$Version.0") { throw 'Wrong edition' }
    $proc = Start-Process -FilePath $exe -ArgumentList '--preview sample.png' -WorkingDirectory $temp -WindowStyle Hidden -Wait -PassThru
    if ($proc.ExitCode -ne 0) { throw 'Preview failed' }
    $image = [Drawing.Bitmap]::FromFile((Join-Path $temp 'sample.png'))
    try {
        $size = if ($Version -eq '2.0.0') { '88x46' } else { '38x16' }
        if ("$($image.Width)x$($image.Height)" -ne $size) { throw 'Wrong preview dimensions' }
        if ($Version -eq '2.0.0') {
            foreach ($top in @(0,23)) {
                $ink = 0
                for ($y = $top; $y -lt $top+23; $y++) {
                    for ($x = 0; $x -lt $image.Width; $x++) {
                        if ($image.GetPixel($x,$y).A -gt 100) { $ink++ }
                    }
                }
                if ($ink -lt 40 -or $image.GetPixel(0,$top).A -ne 0) { throw 'Missing row or transparency' }
            }
        }
    } finally { $image.Dispose() }
    Write-Host "PASS $Version | ZIP, SHA-256, file version, offline preview $size"
} finally {
    foreach ($file in @('CodexQuotaBadges.exe','QUICKSTART.md','LICENSE','sample.png')) {
        $item = Join-Path $temp $file
        if (Test-Path -LiteralPath $item -PathType Leaf) { Remove-Item -LiteralPath $item }
    }
    [IO.Directory]::Delete($temp)
}
