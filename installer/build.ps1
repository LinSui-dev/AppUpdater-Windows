$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
if (!(Test-Path artifacts/tools/wix.exe)) {
    dotnet tool install wix --version 5.0.2 --tool-path artifacts/tools
    if ($LASTEXITCODE) { throw "WiX installation failed" }
}
dotnet publish src -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/bundle
if ($LASTEXITCODE) { throw "Publish failed" }
$sdk = Split-Path (Get-Command dotnet).Source
Copy-Item "$sdk/ThirdPartyNotices.txt" artifacts/bundle/
& artifacts/tools/wix.exe build installer/AppUpdater.wxs -arch x64 -out artifacts/AppUpdater-0.2.0-x64.msi
if ($LASTEXITCODE) { throw "MSI build failed" }
Get-FileHash artifacts/AppUpdater-0.2.0-x64.msi
