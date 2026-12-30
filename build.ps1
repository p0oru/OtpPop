$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!(Test-Path nuget.exe)) {
    Invoke-WebRequest https://dist.nuget.org/win-x86-commandline/latest/nuget.exe -OutFile nuget.exe -UseBasicParsing
}
$signature = Get-AuthenticodeSignature .\nuget.exe
if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation,') { throw 'Check NuGet signature' }
.\nuget.exe install MailKit -Version 5.2.1 -Framework net48 -OutputDirectory packages -Source https://api.nuget.org/v3/index.json -NonInteractive
if ($LASTEXITCODE) { throw 'Package restore failed' }
New-Item bin -ItemType Directory -Force | Out-Null
$refs = foreach ($pkg in Get-ChildItem packages -Directory) {
    foreach ($target in 'net48','net471','net47','net462') {
        $path = Join-Path $pkg.FullName "lib\$target"
        if (Test-Path $path) {
            foreach ($file in Get-ChildItem $path -Filter *.dll) {
                Copy-Item $file.FullName bin -Force
                "/r:bin\$($file.Name)"
            }
            break
        }
    }
}
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /target:winexe /out:bin\OtpPop.exe /r:System.Security.dll @refs App.cs Detector.cs Mail.cs Popup.cs
if ($LASTEXITCODE) { throw 'Build failed' }
