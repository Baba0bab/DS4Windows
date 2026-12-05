# Building from source

How to compile, test and package DS4Windows. All commands run from the root of the repository,
in PowerShell.

- [Prerequisites](#prerequisites)
- [Build and run](#build-and-run)
- [Run the tests](#run-the-tests)
- [Package the installer and the portable zip](#package-the-installer-and-the-portable-zip)
- [Repository layout](#repository-layout)
- [Tips](#tips)

## Prerequisites

| Tool | Needed for | Install |
|---|---|---|
| Windows 10 or 11 x64 | Everything (WPF only builds and runs on Windows) | |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | Building and testing | `winget install Microsoft.DotNet.SDK.10` |
| [Git](https://git-scm.com/) | Getting the source | `winget install Git.Git` |
| [Inno Setup 6](https://jrsoftware.org/isinfo.php) | Packaging the installer only | `winget install JRSoftware.InnoSetup` |

Visual Studio is optional. To use it, open `DS4WindowsWPF.sln` with a version that supports
.NET 10 and the **.NET desktop development** workload.

Check the SDK with `dotnet --list-sdks`: one line must start with `10.0`.

## Build and run

```powershell
git clone https://github.com/Baba0bab/DS4Windows.git
cd DS4Windows
dotnet build DS4Windows/DS4WinWPF.csproj -c Release -p:Platform=x64
```

The program is built in `DS4Windows\bin\x64\Release\net10.0-windows\DS4Windows.exe`. Use
`-c Debug` for a debug build.

**Always pass `-p:Platform=x64`.** The project references prebuilt x64 libraries (ViGEm client,
FakerInput, SharpOSC) from `DS4Windows\libs\x64`; without the platform, the build cannot find
them and fails with errors such as `CS0246`.

Close the DS4Windows you are testing before rebuilding, otherwise its files are locked
(`MSB3027`). From a script: `.\DS4Windows\bin\x64\Release\net10.0-windows\DS4Windows.exe -command Shutdown`.

A build started from `bin` is a portable copy: on first launch it asks where to store its
settings, see [Where your settings are stored](installation.md#where-your-settings-are-stored).
If an installed DS4Windows is also running, close it first: only one instance runs at a time.

## Run the tests

```powershell
dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64
```

The tests use MSTest and cover settings, profile loading and migration, macros, the debouncer,
connection helpers and the updater. They need no controller. Here too, the platform
must be given.

## Package the installer and the portable zip

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

The script reads the version from `<Version>` in `DS4Windows\DS4WinWPF.csproj`, publishes the
app to `installer\publish`, compiles `installer\DS4Windows.iss` with Inno Setup, and writes to
`installer\Output`:

| File | Content |
|---|---|
| `DS4Windows_<version>_x64_Setup.exe` | Installer |
| `DS4Windows_<version>_x64.zip` | Portable copy, with a `DS4Windows\` folder inside (the layout `ds4w.bat` expects) |
| `SHA256SUMS.txt` | SHA-256 checksums of the two files above, in `sha256sum` format with LF line endings |

Add `-SelfContained` to embed the .NET runtime, for PCs without .NET 10. The files then get a
`_selfcontained` suffix and are much larger.

Things to know about the installer script:

- **Never change the `AppId`** in `DS4Windows.iss`: it is what lets a new version install over
  the previous one and keep its settings.
- The installer drops a `DS4Windows.installed` file next to `DS4Windows.exe`. Its presence
  tells DS4Windows that it is an installed copy: settings go to `%APPDATA%\DS4Windows` without
  asking, and updates are installed automatically instead of opening the release page.
- When it is run by the updater (`/SILENT /UPDATE=1`), it starts DS4Windows again at the end.

`installer\publish` and `installer\Output` are ignored by Git.

To publish a version on GitHub, follow [Releasing](releasing.md).

## Repository layout

| Path | Content |
|---|---|
| `DS4Windows/` | The WPF application (`DS4WinWPF.csproj`) |
| `DS4Windows/DS4Control/` | The service: mapping, virtual output devices, settings (`ScpUtil.cs`), updater, driver status |
| `DS4Windows/DS4Library/` | Controller discovery and the input devices: DualShock 4, DualSense, Switch Pro, Joy-Con, DualShock 3, GameCube adapter |
| `DS4Windows/HidLibrary/` | Low-level HID access |
| `DS4Windows/DS4Forms/` | Windows, controls and view models (XAML) |
| `DS4Windows/Translations/` | Interface strings: `Strings.resx` (English) and `Strings.<culture>.resx` |
| `DS4Windows/libs/` | Prebuilt third-party libraries, per platform |
| `DS4Windows/Changelog.md` | Changelog, newest version first |
| `DS4WindowsTests/` | Unit tests (MSTest) |
| `installer/` | Inno Setup script and `build.ps1` |
| `extras/` | Driver installers |
| `utils/` | Scripts used by the upstream GitHub Actions release workflow |
| `docs/` | This documentation |

## Tips

- Build warnings are expected; only errors matter.
- To start from a clean state, delete `DS4Windows\bin` and `DS4Windows\obj`, then build again.
- The log of a test build is in `Logs\ds4windows_log.txt` in the settings folder you chose on
  first launch.
- Profile format changes are documented in [Profile version info](dev/profile-version-info.md).
