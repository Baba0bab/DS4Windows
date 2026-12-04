# Contributing to DS4Windows

Thanks for helping! This fork is maintained in spare time, so clear reports and focused pull
requests make the biggest difference.

- [Before you start](#before-you-start)
- [Reporting a bug](#reporting-a-bug)
- [Asking for a new controller](#asking-for-a-new-controller)
- [Suggesting a feature](#suggesting-a-feature)
- [Translations](#translations)
- [Pull requests](#pull-requests)
- [Code guidelines](#code-guidelines)
- [License of contributions](#license-of-contributions)

## Before you start

- Read the [troubleshooting guide](docs/troubleshooting.md): it covers most problems (controller
  not detected, double input, Steam, Bluetooth).
- Make sure you run the [latest release](https://github.com/Baba0bab/DS4Windows/releases/latest).
- Search the [existing issues](https://github.com/Baba0bab/DS4Windows/issues?q=is%3Aissue),
  open and closed, to avoid duplicates.
- This repository is the continuation of schmaldeo's DS4Windows. Issues about other forks or
  other mapping programs are out of scope.

Security problems must not be reported in public issues: see [SECURITY.md](SECURITY.md).

## Reporting a bug

Open a [bug report](https://github.com/Baba0bab/DS4Windows/issues/new?template=bug_report.yml)
and include:

1. **What happened and what you expected**, in a few sentences.
2. **Steps to reproduce**, as precise as possible.
3. **Your setup**: DS4Windows version (Hotkeys/About), Windows version, controller model and
   connection (USB, Bluetooth, Sony Wireless Adapter), installed or portable copy.
4. **The log file**: `Logs\ds4windows_log.txt` in your settings folder
   (`%APPDATA%\DS4Windows` for an installed copy; **Settings → Utils → Profile Folder** opens it).
   For controller problems, turn on **Enable verbose log** in **Settings → Device Options**
   first, then reproduce the problem.
5. **The driver state** shown in **Settings → Drivers** (hover each driver for its version).
6. For a problem with a specific profile, attach the profile `.xml` file from the `Profiles`
   folder.

> [!IMPORTANT]
> The log contains the IDs (MAC addresses) of your controllers and the paths of your programs.
> Look through it before posting and replace anything you prefer to keep private.

## Asking for a new controller

Open a [controller support request](https://github.com/Baba0bab/DS4Windows/issues/new?template=controller_support.yml)
with:

- the exact model and brand,
- its **VID and PID**: in Device Manager, open the controller's properties, **Details** tab,
  **Hardware Ids** (for example `HID\VID_054C&PID_09CC`),
- what the controller has (touchpad, gyro, lightbar, rumble) and how it connects,
- what happens today in DS4Windows (not detected, detected with wrong buttons…).

Support can only be added for controllers that speak the DualShock 4, DualSense, DualShock 3
or Switch protocols.

## Suggesting a feature

Open a [feature request](https://github.com/Baba0bab/DS4Windows/issues/new?template=feature_request.yml)
describing the problem you want to solve and how you use DS4Windows today. A concrete use case
helps more than a list of options.

## Translations

The interface strings live in `DS4Windows/Translations/`:

- `Strings.resx` holds the English text and is the reference,
- `Strings.<culture>.resx` holds each translation (`Strings.fr.resx`, `Strings.de.resx`…).

To improve a translation, edit its `.resx` file with Visual Studio's resource editor or any
text editor, keeping the `name` of each entry unchanged. Missing entries fall back to English.
To add a language, copy `Strings.resx` to `Strings.<culture>.resx` with a
[.NET culture name](https://learn.microsoft.com/dotnet/api/system.globalization.cultureinfo#culture-names-and-identifiers)
and translate the values.

Check your work by [building DS4Windows](docs/building.md), choosing the language in
**Settings → Interface** and restarting it. Keep placeholders such as `{0}` and keep the text
short enough for the buttons.

## Pull requests

1. **Discuss first** for anything larger than a small fix: open an issue so we can agree on the
   approach before you spend time on it.
2. **Fork** the repository and create a branch from `master`.
3. **Keep it focused**: one change per pull request, no unrelated reformatting or file moves.
   This also keeps future merges from upstream easy.
4. **Build and test** with the commands in [Building from source](docs/building.md):

   ```powershell
   dotnet build DS4Windows/DS4WinWPF.csproj -c Release -p:Platform=x64
   dotnet test DS4WindowsTests/DS4WindowsTests.csproj -p:Platform=x64
   ```

   Add or update tests when you change logic that can be tested without a controller.
5. **Test with a real controller** when you touch input, output or detection, and say in the
   pull request which controllers and connections you tested.
6. **Describe the change** for users: what changes for them and why. The maintainer adds the
   changelog entry when preparing the release.

Pull requests are reviewed for correctness and for their effect on performance: DS4Windows reads
each controller up to 1000 times per second, so work done per input report must stay cheap.
A pull request may be adapted, or declined if no reasonable way to include it is found.

## Code guidelines

- Follow the style of the surrounding code (C#, 4 spaces, braces on their own line).
- Avoid allocations, LINQ and locks in the input path (per-report code in `DS4Library`,
  `DS4Control/Mapping.cs` and the output devices).
- Never block the UI thread or the input thread on each other.
- User-visible text goes in `Translations/Strings.resx`, not in code or XAML.
- Profile format changes need a migration and an entry in
  [Profile version info](docs/dev/profile-version-info.md), so that existing profiles keep
  working.
- Commit messages: one short line in the imperative mood describing the user-visible effect,
  for example *Fix a crash when importing a profile*.

## License of contributions

DS4Windows is licensed under the [GNU GPL v3](LICENSE.txt). By submitting a pull request, you
agree that your contribution is released under the same license.
