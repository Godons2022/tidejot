param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319'
if (!(Test-Path "$framework/csc.exe")) { $framework = Join-Path $env:WINDIR 'Microsoft.NET/Framework/v4.0.30319' }
$destination = if ($OutputDirectory) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory) } else { Join-Path $PSScriptRoot 'bin' }
New-Item -ItemType Directory -Force -Path $destination | Out-Null
Push-Location $PSScriptRoot
try {
    $options = @('/nologo','/target:winexe','/optimize+','/platform:anycpu','/codepage:65001',
        '/win32manifest:src/app.manifest','/win32icon:src/app.ico',"/out:$destination/潮汐笺.exe",
        '/resource:src/Window.xaml,Window.xaml','/resource:src/hills.png,hills.png','/resource:src/app.ico,app.ico',
        '/resource:src/birthday.gif,birthday.gif','/r:System.Runtime.Serialization.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xaml.dll')
    foreach ($art in @('cake','poppy','sail','book')) { $options += "/resource:src/$art.png,$art.png" }
    foreach ($art in @('bay','sand','dusk','mist')) { $options += "/resource:src/tray/$art.ico,$art.ico" }
    foreach ($name in @('WindowsBase','PresentationCore','PresentationFramework','UIAutomationTypes')) {
        $options += "/r:$framework/WPF/$name.dll"
    }
    $sources = (Get-ChildItem src -Filter '*.cs').FullName
    & "$framework/csc.exe" @options @sources
    if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
    Get-Item "$destination/潮汐笺.exe" | Select-Object FullName, Length
} finally { Pop-Location }
