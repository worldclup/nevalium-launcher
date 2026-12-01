# Nevalium Launcher

Multi-instance Roblox launcher for Windows (WPF, .NET 8).

## Install (via terminal)

Open **PowerShell** and run:

```powershell
irm https://raw.githubusercontent.com/worldclup/nevalium-launcher/main/install.ps1 | iex
```

This downloads the latest `NevaliumLauncher.exe`, installs the WebView2 runtime if it is
missing, and adds a Start Menu shortcut. The app is installed to
`%LOCALAPPDATA%\NevaliumLauncher`.

> If the command above reports that no release exists yet, publish one first (see
> [Releasing](#releasing)).

You can also just download `NevaliumLauncher.exe` from the
[Releases page](https://github.com/worldclup/nevalium-launcher/releases) and run it directly —
it is self-contained (no .NET install required).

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
