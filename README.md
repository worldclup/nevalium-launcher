# FlockLauncher (step 1: single PC)

Build:
    dotnet build -c Release
Run:
    dotnet run

Requires Windows 10/11, .NET 8 SDK, WebView2 runtime (preinstalled on Win11).

Flow: Add account -> log in via the Roblox page (2FA works) -> select accounts -> enter Place ID -> Launch selected.

Cookies are encrypted with Windows DPAPI (current user only) in %AppData%\FlockLauncher\accounts.json.
Do not share that file; it cannot be decrypted on another PC/user anyway.

Credit: multi-instance mutex technique from MultiBloxy by Zgoly (MIT).
Add the original MIT license text from https://github.com/Zgoly/MultiBloxy/blob/main/LICENSE to LICENSE-MultiBloxy.txt
