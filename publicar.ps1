# Publica Nomifix como .exe unico autocontenido (win-x64) y arma el ZIP en dist\.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
[xml]$proj = Get-Content Nomifix.csproj -Encoding UTF8
$version = "$($proj.Project.PropertyGroup.Version)".Trim()
$nombre = "Nomifix-$version-win-x64"
$dir = Join-Path 'dist' $nombre
if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }

dotnet publish Nomifix.csproj -c Release -r win-x64 --self-contained true -o $dir `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none -p:ContinuousIntegrationBuild=true
if ($LASTEXITCODE) { exit $LASTEXITCODE }

Copy-Item LICENSE, README.md, README.en.md, CHANGELOG.md, SECURITY.md, CONTRIBUTING.md, THIRD-PARTY-NOTICES.md $dir
Copy-Item assets, docs $dir -Recurse
$lic = New-Item -ItemType Directory (Join-Path $dir 'licenses')
$paquetes = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $env:USERPROFILE '.nuget\packages' }
Copy-Item (Join-Path $paquetes 'searchpioneer.lingua\2.0.0\LICENSE') (Join-Path $lic 'Apache-2.0.txt')
$runtime = Get-ChildItem (Join-Path $paquetes 'microsoft.netcore.app.runtime.win-x64') -Directory -Filter '8.*' |
    Sort-Object { [version]$_.Name } | Select-Object -Last 1
Copy-Item (Join-Path $runtime.FullName 'LICENSE.TXT') (Join-Path $lic 'dotnet-LICENSE.txt')
Copy-Item (Join-Path $runtime.FullName 'THIRD-PARTY-NOTICES.TXT') (Join-Path $lic 'dotnet-THIRD-PARTY-NOTICES.txt')

Compress-Archive -Path "$dir\*" -DestinationPath "dist\$nombre.zip" -Force
Get-FileHash "dist\$nombre.zip" -Algorithm SHA256 | ForEach-Object { "$($_.Hash.ToLower())  $nombre.zip" } |
    Set-Content "dist\$nombre.zip.sha256" -Encoding ascii
Write-Host "Listo: dist\$nombre.zip"
