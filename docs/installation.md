# Installation

This page explains how to install DS4Windows, set up its drivers, keep it up to date, move
from another version and uninstall it.

- [Choose a download](#choose-a-download)
- [Install with the setup program](#install-with-the-setup-program)
- [Portable copy](#portable-copy)
- [One-click script (ds4w.bat)](#one-click-script-ds4wbat)
- [Verify a download](#verify-a-download)
- [Drivers](#drivers)
- [First launch](#first-launch)
- [Updates](#updates)
- [Moving from another DS4Windows version](#moving-from-another-ds4windows-version)
- [Where your settings are stored](#where-your-settings-are-stored)
- [Uninstall](#uninstall)

## Choose a download

Every [release](https://github.com/Baba0bab/DS4Windows/releases) ships the same build in two
forms:

| File | Best for |
|---|---|
| `DS4Windows_<version>_x64_Setup.exe` | Most people. Start menu shortcut, uninstaller, automatic updates |
| `DS4Windows_<version>_x64.zip` | A portable copy on a USB stick or in a folder of your choice. Updates are manual |

Only 64-bit (x64) Windows 10 and 11 are supported.

## Install with the setup program

1. Download `DS4Windows_<version>_x64_Setup.exe` from the
   [latest release](https://github.com/Baba0bab/DS4Windows/releases/latest).
2. Run it. The installer is not code-signed, so SmartScreen may show
   *Windows protected your PC*: click **More info**, then **Run anyway**.
3. Choose who to install for:
   - **Only for me** (default): installs in `%LOCALAPPDATA%\Programs\DS4Windows`, no
     administrator rights needed.
   - **For all users**: installs in `C:\Program Files\DS4Windows` and asks for administrator
     rights.
4. At the end, leave **Install the drivers (ViGEmBus, HidHide)** checked if it is shown. It is
   only offered when ViGEmBus is missing. See [Drivers](#drivers).

What the installer does for you:

- Closes a running DS4Windows cleanly before replacing its files.
- Warns you if the **.NET 10 Desktop Runtime (x64)** is missing and offers to open its
  download page. Setup continues anyway: install the runtime before starting DS4Windows.
- Installing a newer version over an existing one keeps your profiles and settings.
- If **Run At Startup** was already enabled, the startup shortcut is pointed at the installed copy.
- Stores your settings in `%APPDATA%\DS4Windows`, without asking on first launch.

### Silent install

For scripted deployments the installer accepts the standard
[Inno Setup command line options](https://jrsoftware.org/ishelp/index.php?topic=setupcmdline),
for example:

```powershell
.\DS4Windows_4.2.2_x64_Setup.exe /VERYSILENT /CURRENTUSER
```

A silent install does not start DS4Windows or the driver setup afterwards.

## Portable copy

1. Download `DS4Windows_<version>_x64.zip` and extract it where you want, for example
   `D:\Tools\DS4Windows`.
2. Run `DS4Windows.exe`.
3. On first launch, choose where to keep your settings:
   - **Program Folder**: next to `DS4Windows.exe`, fully portable. The folder must be
     writable, so avoid `C:\Program Files`.
   - **Appdata**: in `%APPDATA%\DS4Windows`, shared with any other copy.

Make sure the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0)
and the [Visual C++ Redistributable (x64)](https://aka.ms/vs/17/release/vc_redist.x64.exe) are
installed, then set up the [drivers](#drivers).

## One-click script (ds4w.bat)

[`ds4w.bat`](../ds4w.bat) downloads a release zip, extracts it to `%LOCALAPPDATA%\DS4Windows`
and creates a desktop shortcut. Download it and double-click it; it asks whether to install the
latest version or a specific one.

> [!WARNING]
> The script deletes `%LOCALAPPDATA%\DS4Windows` before extracting the new version. If you
> chose **Program Folder** for your settings in that copy, back up your profiles first, or
> use the setup program instead.

## Verify a download

Each release contains `SHA256SUMS.txt` with the SHA-256 checksum of the installer and the zip.
To check a file in PowerShell:

```powershell
Get-FileHash .\DS4Windows_4.2.2_x64_Setup.exe -Algorithm SHA256
```

Compare the result (case does not matter) with the matching line of `SHA256SUMS.txt`. In Git
Bash or WSL, `sha256sum -c SHA256SUMS.txt --ignore-missing` checks every file at once.

## Drivers

DS4Windows relies on two drivers by [Nefarius](https://github.com/nefarius):

| Driver | Needed? | Role |
|---|---|---|
| [ViGEmBus](https://github.com/nefarius/ViGEmBus) | **Required** | Creates the virtual Xbox 360 / DualShock 4 controllers |
| [HidHide](https://github.com/nefarius/HidHide) | Recommended | Hides the real controller from games, so they only see the virtual one (no double input) |

To install or update them, open the **Settings** tab, **Drivers** section, and click
**Controller/Driver Setup**. You can also run `DS4Windows.exe -driverinstall`.

The **Drivers** section shows the state of each driver with a colored dot:

| Dot | Meaning |
|---|---|
| Grey | Not installed |
| Red | Obsolete or not responding |
| Orange | An update is available, or several ViGEmBus buses are installed |
| Green | Up to date |

Hover the driver name to see the loaded version, the latest known release and what to do to
fix the state.

## First launch

1. Connect a controller with a USB cable, or pair it over Bluetooth in the Windows settings
   (hold **PS** + **Share** on a DualShock 4, **PS** + **Create** on a DualSense, until the
   light flashes).
2. Click **Start** if DS4Windows is not already running its service. The controller appears in
   the **Controllers** tab.
3. Disable Steam Input for PlayStation and Xbox controllers in Steam's controller settings,
   otherwise Steam remaps the virtual controller.

The [user guide](user-guide.md) explains the rest of the interface.

## Updates

DS4Windows checks this repository for a newer release:

- at startup, if **Check for updates at DS4Windows startup** is on and the delay set in
  **Check every** has passed since the last check,
- whenever you click **Check for updates now** (Settings tab, **Application** section), even
  when the automatic check is off.

When a newer version exists, DS4Windows shows its release notes. If you accept:

- **Copy installed with the setup program**: the new installer is downloaded, its SHA-256
  checksum is checked against the release's `SHA256SUMS.txt`, then it installs silently in the
  same folder and with the same options, and DS4Windows starts again. An all-users install
  shows the Windows administrator prompt. The installer log is written to
  `%TEMP%\DS4Windows_update\install.log`.
- **Portable copy**, or if the download or the check fails: a message explains why and the
  release page opens in your browser so you can update by hand.

**Skip this version** hides that version from the automatic check. Pre-releases are never
offered.

## Moving from another DS4Windows version

DS4Windows 4.x reads the profiles of Ryochan7's and schmaldeo's 3.x versions.

1. Close the old DS4Windows, including its tray icon, and remove it from Windows startup if
   it was there.
2. Install this version.
3. Bring your settings:
   - if they were in `%APPDATA%\DS4Windows`, they are picked up automatically;
   - if the old copy was portable, copy `Profiles.xml`, `Auto Profiles.xml`, `Actions.xml`,
     `LinkedProfiles.xml`, `ControllerConfigs.xml`, `OutputSlots.xml` and the `Profiles` folder
     from the old folder to the new settings folder.
4. Re-enable **Run At Startup** in the Settings tab if you used it.

> [!NOTE]
> Older versions updated themselves with a separate `DS4Updater.exe`. This fork does not use it
> anymore: updates go through the setup program, as described above.

## Where your settings are stored

| Copy | Settings folder |
|---|---|
| Installed with the setup program | `%APPDATA%\DS4Windows` |
| Portable, **Appdata** chosen | `%APPDATA%\DS4Windows` |
| Portable, **Program Folder** chosen | The folder that contains `DS4Windows.exe` |

The settings folder contains:

| Item | Content |
|---|---|
| `Profiles.xml` | Application settings |
| `Profiles\` | One `.xml` file per controller profile |
| `Auto Profiles.xml` | Auto Profiles rules |
| `Actions.xml` | Special actions |
| `LinkedProfiles.xml` | Profiles linked to a controller ID |
| `ControllerConfigs.xml` | Per-controller options |
| `OutputSlots.xml` | Output slots kept reserved as Xbox 360 or DualShock 4 (see [Output Slots](user-guide.md#output-slots)) |
| `Logs\ds4windows_log.txt` | Log file, useful in bug reports |

**Profile Folder** and **Program Folder** in the **Utils** section of the Settings tab open these
folders. Back up the whole settings folder to keep or move your configuration.

## Uninstall

- **Installed copy**: Windows Settings → **Apps** → **Installed apps** → **DS4Windows** →
  **Uninstall**. The uninstaller also removes the startup entry and asks whether to delete your
  profiles and settings; the default answer, **No**, keeps them for a later reinstall.
- **Portable copy**: turn off **Run At Startup**, close DS4Windows, then delete its folder, and
  `%APPDATA%\DS4Windows` if you stored the settings there.

The drivers are separate programs: uninstall **ViGEmBus** and **HidHide** from **Installed apps**
if no other program needs them.
