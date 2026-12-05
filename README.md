# DS4Windows

[![Latest release](https://img.shields.io/github/v/release/Baba0bab/DS4Windows?label=release)](https://github.com/Baba0bab/DS4Windows/releases/latest)
[![Downloads](https://img.shields.io/github/downloads/Baba0bab/DS4Windows/total)](https://github.com/Baba0bab/DS4Windows/releases)
[![License: GPL v3](https://img.shields.io/badge/license-GPLv3-blue)](LICENSE.txt)
![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011%20x64-0078D6)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)

Use your PlayStation, Switch and compatible controllers on Windows. DS4Windows reads the
controller and creates a virtual **Xbox 360** or **DualShock 4** controller, so games that
only understand Xbox controllers work out of the box, with remapping, profiles, gyro,
touchpad, lightbar and rumble support.

This repository is a **maintained continuation** of
[schmaldeo/DS4Windows](https://github.com/schmaldeo/DS4Windows), which stopped at version
3.9.9. Its goal is simple: fix the connection problems and crashes the last official version
left behind, while keeping DS4Windows just as familiar, with your profiles and settings carried
over. See [Why this fork](#why-this-fork).

## Contents

- [Why this fork](#why-this-fork)
- [Features](#features)
- [Supported controllers](#supported-controllers)
- [Quick start](#quick-start)
- [Requirements](#requirements)
- [Documentation](#documentation)
- [Building from source](#building-from-source)
- [Contributing and reporting bugs](#contributing-and-reporting-bugs)
- [Credits](#credits)
- [License](#license)

## Why this fork

DS4Windows 3.9.9 was the last official release: its author stopped the project with
connection and stability problems still open. This fork exists to fix them, not to reinvent
DS4Windows. It has two goals.

### 1. A controller that connects every time, and an app that does not crash

- **Reliable connection and detection.** Controllers are no longer left locked or disabled in
  Windows after exclusive mode, device handles are released properly, and one faulty device no
  longer stops the whole scan. Controllers that Windows lists but cannot use are repaired, and
  DS4Windows rescans on its own and waits for ViGEmBus after sleep instead of giving up. The
  Settings tab shows the state of the ViGEmBus and HidHide drivers, and what to do when one is
  missing or outdated.
- **Stability.** Many crashes are fixed across the profiles, the profile editor, special
  actions, Auto Profiles, startup and shutdown, and when another program locks a settings file.
  When something goes wrong, the error is written to the log instead of closing the app.
- **Kept up to date.** DS4Windows now runs on .NET 10 (the .NET 8 runtime used by 3.9.9
  reached end of support on 2026-11-10), with updated dependencies, and the setup program keeps
  it up to date for you, checking each download against its SHA-256 checksum.

### 2. A switch that does not leave you lost

- **The interface you know.** Windows, tabs and options are the same as before, with the same
  layout. Only the look is refreshed, with Windows 11 style light and dark themes; the Settings
  tab groups its options in sections, and tooltips explain the less obvious ones.
- **Your profiles and settings carry over.** DS4Windows 4.x reads the profiles, Auto Profiles,
  special actions and settings of 3.x as they are. If they are in `%APPDATA%\DS4Windows`, the
  usual place, there is nothing to do; a portable copy only needs its files copied over. See
  [Moving from another DS4Windows version](docs/installation.md#moving-from-another-ds4windows-version).

Every change is listed, version by version, in the [changelog](DS4Windows/Changelog.md).

## Features

- **Virtual Xbox 360 or DualShock 4 output** through the ViGEmBus driver, up to 8
  controllers at once.
- **Profiles**: remap every button, stick, trigger, touchpad and gyro input to a controller,
  keyboard or mouse action, with deadzones, response curves and sensitivity per axis.
- **Auto Profiles**: switch profile automatically when a given program or window is in focus.
- **Special actions and macros**: launch programs, load profiles, press key sequences or
  disconnect a Bluetooth controller from a button combination.
- **Gyro and touchpad**: use them as a mouse, a joystick or controller buttons, or pass them
  through to games that support them.
- **Lightbar and rumble**: battery color, custom colors, rainbow mode, rumble strength.
- **Hide the real controller** (exclusive mode or HidHide) so games only see the virtual one
  and you get no double input.
- **UDP server (DSU / Cemuhook)** to send motion data to emulators such as Cemu or Dolphin, and
  **OSC** control and monitoring for other programs.
- **Automatic updates** for installed copies, with SHA-256 verification.
- Light and dark theme, and an interface translated into more than 20 languages.

## Supported controllers

| Family | Controllers |
|---|---|
| Sony | DualShock 4 (v1 and v2), DualSense, DualSense Edge, Sony Wireless Adapter, DualShock 3 through [DsHidMini](https://github.com/nefarius/DsHidMini) |
| Nintendo | Switch Pro Controller, Joy-Con (single, pair or charging grip), GameCube controllers through a GameCube adapter in PC mode (Mayflash and compatible) |
| Third party | Many licensed PS4 controllers (Razer, Nacon, Hori, Scuf, Astro, PowerA…) |

First-party hardware is strongly recommended: clones often report themselves wrongly and
may not work. See the [full list and connection tips](docs/supported-controllers.md).

## Quick start

1. Download **`DS4Windows_<version>_x64_Setup.exe`** from the
   [latest release](https://github.com/Baba0bab/DS4Windows/releases/latest) and run it.
2. At the end of the setup, keep **Install the drivers (ViGEmBus, HidHide)** checked if it is
   shown, and follow the driver setup window.
3. Connect your controller (USB cable or Bluetooth), then click **Start** in DS4Windows.
4. In Steam's controller settings, turn off Steam Input for PlayStation and Xbox controllers
   (called *PlayStation / Xbox Configuration Support* in older Steam versions), otherwise
   Steam remaps the virtual controller.

Prefer a portable copy, an all-users install or the one-click script? Every option is
described in the [installation guide](docs/installation.md).

Each release contains:

| File | What it is |
|---|---|
| `DS4Windows_<version>_x64_Setup.exe` | Installer. Recommended: installs without admin rights, keeps your profiles, updates itself |
| `DS4Windows_<version>_x64.zip` | Portable copy, extract it anywhere |
| `SHA256SUMS.txt` | SHA-256 checksums of the two files above |

> The installer is not code-signed. On a first run Windows SmartScreen may show
> *Windows protected your PC*: click **More info**, then **Run anyway**.

## Requirements

- Windows 10 or 11, 64-bit.
- [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0). The
  installer warns you and opens the download page if it is missing.
- [Visual C++ Redistributable 2015-2022 (x64)](https://aka.ms/vs/17/release/vc_redist.x64.exe).
- [ViGEmBus](https://github.com/nefarius/ViGEmBus) driver, required. DS4Windows installs it for you.
- [HidHide](https://github.com/nefarius/HidHide) driver, recommended to avoid double input.
- A USB cable, or Bluetooth using the **Microsoft Bluetooth stack** (built-in or a standard
  USB adapter). Vendor Bluetooth stacks such as CSR/Toshiba are not supported.

## Documentation

| Guide | Read it to… |
|---|---|
| [Installation](docs/installation.md) | install, update, move from another version, uninstall |
| [User guide](docs/user-guide.md) | learn every tab: controllers, profiles, auto profiles, settings |
| [Supported controllers](docs/supported-controllers.md) | check your controller and how to connect it |
| [Troubleshooting](docs/troubleshooting.md) | fix a controller that is not detected, double input, Steam, Bluetooth lag |
| [Command line](docs/command-line.md) | start options and commands to control a running DS4Windows |
| [Building from source](docs/building.md) | compile, test and package DS4Windows |

The [documentation index](docs/README.md) lists every page, including the developer notes.
The full history of changes is in the [changelog](DS4Windows/Changelog.md).

## Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```powershell
git clone https://github.com/Baba0bab/DS4Windows.git
cd DS4Windows
dotnet build DS4Windows/DS4WinWPF.csproj -c Release -p:Platform=x64
dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64
```

The build lands in `DS4Windows\bin\x64\Release\net10.0-windows\DS4Windows.exe`. Packaging the
installer and publishing a release are covered in [Building from source](docs/building.md) and
[Releasing](docs/releasing.md).

## Contributing and reporting bugs

Bug reports, translations and pull requests are welcome. Please read
[CONTRIBUTING.md](CONTRIBUTING.md) first: it explains what to include in a bug report (your
log file helps a lot) and how to prepare a pull request. Security issues should be reported
privately as described in [SECURITY.md](SECURITY.md).

## Credits

DS4Windows exists thanks to the people who built it before this fork:

- **Scarlet.Crush, InhexSTER, HecticSeptic and electrobrains**, authors of the original
  DS4Tool and DS4Windows,
- **Jays2Kings**, who developed DS4Windows from 2013 to 2016,
- **Ryochan7 (Travis Nickles)**, who maintained and greatly extended it from 2017 to 2023,
- **schmaldeo**, who maintained it until 3.9.9 and added button debouncing and the stick
  drift calibration tool,
- **sunnyqeen**, for the DualShock 3 pitch and roll simulation,
- every contributor listed in [contributors.txt](contributors.txt),
- **Nefarius** for the [ViGEmBus](https://github.com/nefarius/ViGEmBus) and
  [HidHide](https://github.com/nefarius/HidHide) drivers.

Third-party code included in the source is listed in [NOTICE.txt](NOTICE.txt).

## License

DS4Windows is free software released under the
[GNU General Public License v3.0](LICENSE.txt). You can redistribute and modify it under the
terms of that license.
