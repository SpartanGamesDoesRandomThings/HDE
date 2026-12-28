$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /out:HDE.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Runtime.Serialization.dll /r:System.IO.Compression.dll /resource:fields.gz,fields.gz Startup.cs App.cs Monitor.cs Audit.cs Editor.cs Research.cs Updates.cs
if ($LASTEXITCODE -ne 0) { throw "HDE build failed" }
& $csc /nologo /platform:x64 /out:Tests.exe /r:HDE.exe /r:System.Drawing.dll /r:System.Runtime.Serialization.dll tests\Tests.cs
if ($LASTEXITCODE -ne 0) { throw "Test build failed" }
& .\Tests.exe
if ($LASTEXITCODE -ne 0) { throw "Tests failed" }
$version = (Get-Item .\HDE.exe).VersionInfo.ProductVersion
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Expected a three-part product version" }
$sha = (Get-FileHash .\HDE.exe -Algorithm SHA256).Hash.ToLowerInvariant()
@{version=$version;sha256=$sha} | ConvertTo-Json | Set-Content -Encoding ascii channel.json
