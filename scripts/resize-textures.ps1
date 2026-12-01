$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$workRoot = 'C:\Users\jingli\Downloads\codex-workspace\turtle-desktop-work'
$assetRoot = Join-Path $PSScriptRoot '..\assets'
for ($i = 0; $i -lt 3; $i++) {
    $sourceImage = [System.Drawing.Image]::FromFile((Join-Path $workRoot "scan-texture-$i.jpg"))
    $bitmap = New-Object System.Drawing.Bitmap 1024, 1024
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawImage($sourceImage, 0, 0, 1024, 1024)
    $bitmap.Save((Join-Path $assetRoot "reeves-$i.jpg"), [System.Drawing.Imaging.ImageFormat]::Jpeg)
    $graphics.Dispose()
    $bitmap.Dispose()
    $sourceImage.Dispose()
}
