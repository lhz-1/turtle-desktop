$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot
$buildDir = Join-Path $projectRoot 'build'
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
$arguments = @('/nologo', '/utf8output', '/target:winexe', '/platform:x64', '/optimize+', '/debug-', '/codepage:65001', ('/out:' + (Join-Path $buildDir 'TurtleIsle.exe')), '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll') + $sources
$arguments += ('/win32icon:' + (Join-Path (Join-Path $projectRoot 'assets') 'app.ico'))
$runtimeNames = @('reeves.tmesh', 'reeves-0.jpg', 'reeves-1.jpg', 'reeves-2.jpg')
$runtimeAssets = Join-Path $buildDir 'assets'
New-Item -ItemType Directory -Path $runtimeAssets -Force | Out-Null
foreach ($runtimeName in $runtimeNames) {
    $assetPath = Join-Path (Join-Path $projectRoot 'assets') $runtimeName
    if (-not (Test-Path -LiteralPath $assetPath)) { throw "缺少运行资源：$runtimeName" }
    Copy-Item -LiteralPath $assetPath -Destination (Join-Path $runtimeAssets $runtimeName) -Force
}
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw '编译失败' }
Write-Output (Join-Path $buildDir 'TurtleIsle.exe')
