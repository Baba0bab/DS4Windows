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
3.9.9. Starting with 4.0.0 it runs on .NET 10, has a modernized interface, installs and
updates itself through a real setup program, and fixes many controller connection and
detection problems. See [What's different in this fork](#whats-different-in-this-fork).

## Contents

- [Features](#features)
- [Supported controllers](#supported-controllers)
- [Quick start](#quick-start)
- [Requirements](#requirements)
- [Documentation](#documentation)
- [What's different in this fork](#whats-different-in-this-fork)
- [Building from source](#building-from-source)
- [Contributing and reporting bugs](#contributing-and-reporting-bugs)
- [Credits](#credits)
- [License](#license)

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
| Nintendo | Switch Pro Controller, Joy-Con (single, pair or charging grip) |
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

## What's different in this fork

Highlights since the upstream 3.9.9 release:

- **.NET 10**: the .NET 8 runtime used by 3.9.9 reached end of support on 2026-11-10.
  Dependencies are updated too.
- **Setup program and automatic updates**: the installer keeps your profiles, and accepting an
  update downloads it, checks its SHA-256 checksum and installs it silently.
- **More reliable controller detection**: no more leaked device handles or controllers left
  disabled after exclusive mode, automatic repair of controllers that Windows lists but cannot
  use, automatic rescan, retry when ViGEmBus is not ready after sleep.
- **Driver status in Settings**: ViGEmBus and HidHide state at a glance, with what to do to fix it.
- **Modernized interface**: Windows 11 style light and dark themes, a reorganized Settings tab
  and tooltips explaining the options.
- **Many crash fixes** in profiles, the profile editor, special actions and Auto Profiles.

Details for each version are in the [changelog](DS4Windows/Changelog.md).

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
