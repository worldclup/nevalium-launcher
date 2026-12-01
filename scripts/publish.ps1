# Build a single-file, self-contained NevaliumLauncher.exe into .\publish
# Run from the project root:  pwsh .\scripts\publish.ps1
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    dotnet publish FlockLauncher.csproj -c Release -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -o publish
    Write-Host "`nDone -> $(Join-Path (Get-Location) 'publish\NevaliumLauncher.exe')" -ForegroundColor Green
}
finally { Pop-Location }
