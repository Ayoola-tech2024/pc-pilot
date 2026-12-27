# Contributing to PC Pilot

Thanks for helping make **PC Pilot** faster, safer, and sharper!

## Core Principle: Zero External Dependencies

PC Pilot stays tiny and instant to install because it requires **only**:
- **Node.js 22+** (built-in `WebSocket` and `fetch` — please do not add npm packages)
- **Built-in Windows `.NET Framework 4.0 csc.exe`** (no NuGet, no Visual Studio, no Python)

## Important Compiler Rule (C# 5 Only)

Windows' built-in `csc.exe` targets **C# 5**. When editing `pc_pilot_host.cs` or `setup_gui.cs`, avoid C# 6+ syntax:
- No `$"..."` string interpolation (use `+` or `string.Format`)
- No `?.` null-conditional operators
- No `nameof(...)`, tuples, `out var`, or pattern matching
- Always qualify `System.Drawing.Point` / `System.Drawing.Size` (since `System.Windows` is also imported)

## Local Checks

```powershell
# Syntax check Node controller
node --check pc-pilot.mjs

# Compile native host & GUI setup
powershell -ExecutionPolicy Bypass -File .\setup.ps1
```

Every pull request automatically runs GitHub Actions on `windows-latest` to verify PowerShell syntax, Node 22 syntax, and clean compilation with `csc.exe /warn:4`.

## Good First Issues

- Add more voice presets & live preview button in `setup_gui.cs`
- Add configurable hotkeys (custom mute / live-vision bindings)
- Add unit tests for `batch_actions` and `resolveTarget` coordinate math in `pc-pilot.mjs`
- Test and document mixed-DPI / portrait secondary monitor edge cases
