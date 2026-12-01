# Nevalium Launcher installer (private repo)
#
# Prerequisite: access to the repo + GitHub CLI signed in once:
#     winget install GitHub.cli    (if gh is not installed)
#     gh auth login
#
# Then install / update with one line:
#     gh api repos/worldclup/nevalium-launcher/contents/install.ps1 -H "Accept: application/vnd.github.raw" | iex

$ErrorActionPreference = 'Stop'

$Repo = 'worldclup/nevalium-launcher'
$App  = 'NevaliumLauncher'
$Name = 'Nevalium Launcher'

$dir = Join-Path $env:LOCALAPPDATA $App
$exe = Join-Path $dir "$App.exe"
New-Item -ItemType Directory -Force -Path $dir | Out-Null

$gh = Get-Command gh -ErrorAction SilentlyContinue
if ($gh) {
    Write-Host "Downloading the latest $Name via GitHub CLI ..." -ForegroundColor Cyan
    # No tag = latest release.
    gh release download --repo $Repo --pattern "$App.exe" --dir $dir --clobber
}
else {
    # Fallback: a Personal Access Token with 'Contents: Read' on the repo.
    $token = if ($env:GH_TOKEN) { $env:GH_TOKEN } elseif ($env:GITHUB_TOKEN) { $env:GITHUB_TOKEN } else { $null }
    if (-not $token) {
        throw "This is a private repo. Install GitHub CLI (https://cli.github.com) and run 'gh auth login', " +
              "or set `$env:GH_TOKEN to a token with 'Contents: Read' before running this script."
    }
    $api = @{ Authorization = "Bearer $token"; 'User-Agent' = 'nevalium-installer'; Accept = 'application/vnd.github+json' }
    Write-Host "Looking up the latest release of $Repo ..." -ForegroundColor Cyan
    $release = Invoke-RestMethod "https://api.github.com/repos/$Repo/releases/latest" -Headers $api
    $asset = $release.assets | Where-Object { $_.name -eq "$App.exe" } | Select-Object -First 1
    if (-not $asset) { throw "Could not find $App.exe in the latest release ($($release.tag_name))." }
    Write-Host "Downloading $Name $($release.tag_name) ..." -ForegroundColor Cyan
    $dl = @{ Authorization = "Bearer $token"; 'User-Agent' = 'nevalium-installer'; Accept = 'application/octet-stream' }
    Invoke-WebRequest -Uri $asset.url -Headers $dl -OutFile $exe
}

# Make sure the WebView2 runtime is present (needed for the Roblox login window).
$wv2Keys = @(
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
    'HKLM:\SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}',
    'HKCU:\SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
)
$hasWebView2 = $false
foreach ($k in $wv2Keys) {
    try { if ((Get-ItemProperty -Path $k -Name pv -ErrorAction Stop).pv) { $hasWebView2 = $true; break } } catch {}
}
if (-not $hasWebView2) {
    Write-Host "WebView2 runtime not found - installing it ..." -ForegroundColor Yellow
    $boot = Join-Path $env:TEMP 'MicrosoftEdgeWebview2Setup.exe'
    Invoke-WebRequest -Uri 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -OutFile $boot `
        -Headers @{ 'User-Agent' = 'nevalium-installer' }
    Start-Process -FilePath $boot -ArgumentList '/silent','/install' -Wait
}

# Start Menu shortcut.
$shell = New-Object -ComObject WScript.Shell
$startMenu = Join-Path ([Environment]::GetFolderPath('Programs')) "$Name.lnk"
$sc = $shell.CreateShortcut($startMenu)
$sc.TargetPath = $exe
$sc.WorkingDirectory = $dir
$sc.Description = "$Name - multi-instance Roblox launcher"
$sc.Save()

Write-Host ""
Write-Host "$Name installed." -ForegroundColor Green
Write-Host "  Location : $exe"
Write-Host "  Launch   : Start Menu -> '$Name', or run the path above."
