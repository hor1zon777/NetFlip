param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if (-not (Test-Path $framework)) { $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319' }
    $compiler = Join-Path $framework 'csc.exe'
    $options = @('/nologo', '/codepage:65001', '/optimize+', '/platform:anycpu', '/r:System.Management.dll',
        "/r:$framework\WPF\WindowsBase.dll", "/r:$framework\WPF\PresentationCore.dll",
        "/r:$framework\WPF\PresentationFramework.dll", '/r:System.Xaml.dll', '/resource:src\Main.xaml,Main.xaml')
    $sources = @('src\Adapters.cs', 'src\App.cs')
    if ($Test) {
        New-Item -Path 'artifacts\tmp' -ItemType Directory -Force | Out-Null
        & $compiler @options /target:exe /main:EthernetSwitch.Tests /out:artifacts\tmp\Tests.exe @sources tests\Tests.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        & .\artifacts\tmp\Tests.exe
        if ($LASTEXITCODE) { throw 'Tests failed.' }
    } else {
        & $compiler @options /target:winexe /win32manifest:src\app.manifest /win32icon:src\App.ico /out:以太网开关.exe @sources
        if ($LASTEXITCODE) { throw 'Build failed.' }
        Get-Item .\以太网开关.exe
    }
} finally {
    Pop-Location
}
