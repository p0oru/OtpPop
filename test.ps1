$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$refs = Get-ChildItem bin -Filter *.dll | ForEach-Object { "/r:$($_.FullName)" }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:bin\Tests.exe @refs Tests.cs Mail.cs Detector.cs Popup.cs
if ($LASTEXITCODE) { throw 'Test build failed' }
.\bin\Tests.exe @args
if ($LASTEXITCODE) { throw 'Test failure' }
