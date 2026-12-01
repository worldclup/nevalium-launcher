# Nevalium Launcher

Multi-instance Roblox launcher for Windows (WPF, .NET 8).

## Install (via terminal)

This is a **private** repo, so downloads need to be authenticated with a GitHub account
that has access. The easiest way is the [GitHub CLI](https://cli.github.com):

```powershell
winget install GitHub.cli     # once, if you don't have gh
gh auth login                 # once, sign in to your GitHub account
```

Then install (or update) with one line:

```powershell
gh api repos/worldclup/nevalium-launcher/contents/install.ps1 -H "Accept: application/vnd.github.raw" | iex
```

This downloads the latest `NevaliumLauncher.exe`, installs the WebView2 runtime if it is
missing, and adds a Start Menu shortcut. The app is installed to
`%LOCALAPPDATA%\NevaliumLauncher`.

The exe is self-contained (no .NET install required).

### Just the exe

If you only want the file:

```powershell
gh release download --repo worldclup/nevalium-launcher --pattern NevaliumLauncher.exe
```

### Without GitHub CLI

Set a Personal Access Token with **Contents: Read** on the repo, then run the installer:

```powershell
$env:GH_TOKEN = "github_pat_..."
$h = @{ Authorization = "Bearer $env:GH_TOKEN"; 'User-Agent' = 'nevalium'; Accept = 'application/vnd.github.raw' }
(irm "https://api.github.com/repos/worldclup/nevalium-launcher/contents/install.ps1" -Headers $h) | iex
```

The installer reads `$env:GH_TOKEN` to download the release asset.

## Usage

Add account → log in via the Roblox page (2FA works) → check the accounts you want →
pick a map (or assign one per account) → Run.

- **Run / Stop (toolbar):** acts on every checked account (queued with a delay between launches).
- **Run / Stop (per row):** acts on a single account; Run is disabled while it is already running.
- **Manage maps:** add or remove saved maps, then assign them to accounts.

Cookies are encrypted with Windows DPAPI (current user only) in
`%AppData%\FlockLauncher\accounts.json`. Do not share that file; it cannot be decrypted on
another PC/user anyway.

## Build from source

Requires Windows 10/11 and the **.NET 8 SDK**.

```powershell
dotnet build -c Release      # build
dotnet run                   # run
pwsh .\scripts\publish.ps1   # produce a single-file self-contained exe in .\publish
```

WebView2 runtime is required (preinstalled on Windows 11).

## Releasing

Pushing a version tag builds the exe and publishes a GitHub Release automatically
(see [.github/workflows/release.yml](.github/workflows/release.yml)):

```powershell
git tag v1.0.0
git push origin v1.0.0
```

After the Action finishes, the `install.ps1` one-liner above will pick up the new release.

## Credits

Multi-instance mutex technique from [MultiBloxy](https://github.com/Zgoly/MultiBloxy) by Zgoly (MIT).
Add the original MIT license text to `LICENSE-MultiBloxy.txt`.
