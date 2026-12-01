$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$buildDir = Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
$arguments = @('/nologo', '/utf8output', '/target:winexe', '/platform:x64', '/optimize+', '/debug-', '/codepage:65001', ('/out:' + (Join-Path $buildDir 'TurtleIsle.exe')), '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll') + $sources
$assetFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'assets') -File | Where-Object { $_.Extension -eq '.tmesh' -or $_.Extension -eq '.jpg' })
foreach ($assetFile in $assetFiles) { $arguments += ('/resource:' + $assetFile.FullName + ',TurtleIsle.' + $assetFile.Name) }
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw '编译失败' }
Write-Output (Join-Path $buildDir 'TurtleIsle.exe')
