param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$runtime = Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1
$meta = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Sort-Object FullName -Descending | Select-Object -First 1
$refs = @("$fx\WPF\WindowsBase.dll","$fx\WPF\PresentationFramework.dll","$fx\WPF\PresentationCore.dll",
    "$fx\System.Xaml.dll","$fx\System.Windows.Forms.dll","$fx\System.Drawing.dll","$fx\System.Runtime.WindowsRuntime.dll",
    $runtime.FullName,$meta.FullName)
$opts = @('/nologo','/codepage:65001','/optimize+','/platform:x64') + ($refs | ForEach-Object { "/r:$_" })
[void][IO.Directory]::CreateDirectory("$PSScriptRoot\bin")
if ($Test) {
    & "$fx\csc.exe" @opts /out:bin\Checks.exe src\Display.cs src\Logic.cs tests\Checks.cs
    if ($LASTEXITCODE) { throw 'Tests did not compile' }
    & .\bin\Checks.exe
    if ($LASTEXITCODE) { throw 'Validation failed' }
} else {
    & "$fx\csc.exe" @opts /target:winexe /out:bin\LumaDock.exe /win32manifest:app.manifest /win32icon:assets\LumaDock.ico /resource:assets\LumaDock.ico,LumaDock.ico /resource:src\Panel.xaml,Panel.xaml src\*.cs
    if ($LASTEXITCODE) { throw 'Build failed' }
}

