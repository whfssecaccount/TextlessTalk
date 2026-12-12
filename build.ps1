$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force bin | Out-Null
$compiler = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in "UIAutomationClient","UIAutomationTypes","WindowsBase") {
    $dll = Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\$name\v4*\$name.dll" | Select-Object -First 1
    if (!$dll) { throw "Missing .NET Framework assembly: $name" }
    "/reference:$($dll.FullName)"
}
$out = if ($args -contains "-Stage") { "bin\TextlessTalk.next.exe" } else { "bin\TextlessTalk.exe" }
& $compiler /nologo /codepage:65001 /target:winexe /optimize+ /out:$out @refs PasteOnce.cs Recorder.cs Duck.cs TextlessTalk.cs Settings.cs BindingTest.cs
if ($LASTEXITCODE) { throw 'Build failed' }
if ($args -contains '-Test') {
    & $compiler /nologo /codepage:65001 /main:Tests /out:bin\Tests.exe @refs PasteOnce.cs Recorder.cs Duck.cs TextlessTalk.cs Settings.cs BindingTest.cs Tests.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & .\bin\Tests.exe
    if ($LASTEXITCODE) { throw 'Tests failed' }
}
