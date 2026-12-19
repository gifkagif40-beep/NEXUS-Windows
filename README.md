# NEXUS — Windows system companion

Native Windows desktop app built with C# and WPF. Target: Windows 10/11, .NET 8.

## Current prototype
- Local CPU and RAM monitoring (3-second interval).
- Process list (read-only).
- On-demand local drive capacity overview.
- Dark graphite UI with lightweight gradient highlights.
- No background disk scan, no automatic process termination, no automatic file deletion.

## Build locally
Install the .NET 8 SDK on Windows, then run:
```powershell
dotnet build NEXUS.sln -c Release
dotnet run --project Nexus/Nexus.csproj
```

## GitHub Actions
Pushes to main and manual dispatch build a self-contained Windows x64 single-file executable. Download the `NEXUS-Windows-x64` artifact from the Actions run.

This is an early prototype. Temperature sensors, tray integration, workspaces, installer and additional diagnostics are not implemented yet.

The first CI compile exposed a WPF-only XAML property mismatch; the property has been removed and the build is being retried.
