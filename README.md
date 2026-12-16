# BetterOS.Gui (Uno Platform)

> **⚠️ Read the license before you use this software.**
>
> BetterOS.Gui is part of BetterOS, which is **proprietary, source-available
> software, not open source.** Using it requires a paid yearly license that you request
> from the author and that is granted per person. Pricing starts at **$10/year**;
> companies pay for every person who uses it (10 or more employees: $100 per person).
>
> - **No AI use** of any kind on this code (no scanning, no assistants, no training)
>   without personal written permission.
> - **No reverse engineering.** **No educational use.**
> - **No warranty and no security guarantee.**
>
> Full terms: **[LICENSE.md](LICENSE.md)**. By using the software you agree to them.

Cross-platform front end for the BetterOS Shell: Windows, macOS and Linux
from one `net10.0-desktop` build (Uno Platform, Skia rendering).

The GUI never touches Core. Each command window launches the Shell with
`--host` and talks to it over stdin/stdout (BetterOS.Hosting); the Shell
builds, loads and rebuilds Core itself.

## Requirements

- .NET 10 SDK
- The main BetterOS solution next to this one (see `Directory.Build.props`),
  with BetterOS.Graphics, BetterOS.Hosting and the Shell's host mode.
- Linux: an X11 session (or the framebuffer), plus the usual Skia/fontconfig
  libraries.

## Run

    dotnet run --project BetterOS.Gui -f net10.0-desktop

## Publish

    dotnet publish BetterOS.Gui -c Release -f net10.0-desktop -r win-x64   --self-contained
    dotnet publish BetterOS.Gui -c Release -f net10.0-desktop -r osx-arm64 --self-contained
    dotnet publish BetterOS.Gui -c Release -f net10.0-desktop -r linux-x64 --self-contained

## Files

Settings and state (`settings.json`, `state.json`, `gui.log`) live in
`BetterOS/Gui` under the per-user application-data folder:
`%AppData%` on Windows, `~/.config` on Linux,
`~/Library/Application Support` on macOS.

## Project docs

Each project has a `README.md` beside its code.

| Project | README |
|---|---|
| The host (window, docking, command windows, loading of everything hot) | [BetterOS.Gui](BetterOS.Gui/README.md) |
| The contract between the GUI and what it loads | [BetterOS.Gui.Abstractions](BetterOS.Gui.Abstractions/README.md) |
| The hot panels | [BetterOS.Gui.Panels](BetterOS.Gui.Panels/README.md) |
| The hot tab bar | [BetterOS.Gui.Chrome](BetterOS.Gui.Chrome/README.md) |
| The command framework panel packages are built on | [BetterOS.Panels.Commands](BetterOS.Panels.Commands/README.md) |
| Panel packages (Git is the first) and their checks | [Panels](Panels/README.md), [Panels/Git](Panels/Git/README.md), [Panels/Tests](Panels/Tests/README.md) |
| The cloud relay | [BetterOS.ProxyServer](BetterOS.ProxyServer/README.md) |
| The phone app | [BetterOS.UI.Mobile](BetterOS.UI.Mobile/README.md) |
| The page reader (a Chrome extension) | [BetterOS.UI.Browser](BetterOS.UI.Browser/README.md) |
| PowerShell helpers | [Tools](Tools/README.md) |

The Shell, Core and the services are in the `BetterOS` repository.