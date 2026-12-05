# Troubleshooting

Start by opening the **Log** tab: most problems are explained there. The same messages are in
`Logs\ds4windows_log.txt` inside the
[settings folder](installation.md#where-your-settings-are-stored).

- [DS4Windows does not start](#ds4windows-does-not-start)
- [Windows protected your PC (SmartScreen)](#windows-protected-your-pc-smartscreen)
- [The controller is not detected](#the-controller-is-not-detected)
- [A controller is disabled in Device Manager](#a-controller-is-disabled-in-device-manager)
- [No virtual controller in games](#no-virtual-controller-in-games)
- [Games see two controllers (double input)](#games-see-two-controllers-double-input)
- [Steam remaps the controller or the mouse moves on its own](#steam-remaps-the-controller-or-the-mouse-moves-on-its-own)
- [Bluetooth lag or disconnections](#bluetooth-lag-or-disconnections)
- [A game ignores the controller while DS4Windows runs](#a-game-ignores-the-controller-while-ds4windows-runs)
- [The update does not install](#the-update-does-not-install)
- [Settings are lost or saved in two places](#settings-are-lost-or-saved-in-two-places)
- [Still stuck?](#still-stuck)

## DS4Windows does not start

- Install the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0).
  The *Desktop* runtime is required, the plain .NET runtime is not enough.
- Install the [Visual C++ Redistributable (x64)](https://aka.ms/vs/17/release/vc_redist.x64.exe).
- Only one DS4Windows runs at a time: starting it again signals the running copy instead. If no
  window appears, look for its icon in the notification area (the `^` arrow next to the clock).

## Windows protected your PC (SmartScreen)

The installer and the program are not code-signed, so SmartScreen may warn about them on a
first run. Click **More info**, then **Run anyway**. You can check that the file is genuine with
its [SHA-256 checksum](installation.md#verify-a-download).

## The controller is not detected

1. Check that the service is started (the button shows **Stop**).
2. Try a USB cable first. Some cables only charge and carry no data.
3. Make sure the controller is [supported](supported-controllers.md) and that its family is
   enabled in **Settings → Controllers → Device Options**.
4. Close programs that may hold the controller exclusively (Steam, another mapper such as
   DS4Windows from another folder, reWASD, InputMapper…). The log names supported controllers
   that cannot be opened, with the reason, for example *used by another application*.
5. Unplug and replug the controller. DS4Windows also rescans by itself while a supported
   controller is visible but unused.

## A controller is disabled in Device Manager

If the lightbar of a DualShock 4 keeps flashing and DS4Windows does not see it, Windows may have
left the controller disabled, typically after **Hide DS4 Controller** (exclusive mode) was
interrupted. DS4Windows 4.1.1 and later re-enable such controllers automatically on the next
scan, but other programs can cause the same problem.

To fix it by hand:

1. Open Device Manager (`Win + X` → **Device Manager**).
2. Expand **Human Interface Devices** and look for an **HID-compliant game controller** with a
   down-arrow icon.

   ![A disabled HID-compliant game controller in Device Manager](images/disabled-device-example.png)

3. Right-click it and choose **Enable device**.

Plugging the controller into another USB port is a quick way to tell whether this is the problem.

## No virtual controller in games

- Check the **Drivers** section of the Settings tab: ViGEmBus must be green. If it is grey or
  red, click **Controller/Driver Setup**. See [Drivers](installation.md#drivers).
- If several ViGEmBus buses are installed (orange dot), remove the extra ones with
  **Open Device Manager**, as explained in the tooltip. Extra buses can create ghost
  controllers.
- **Utils → Controllers seen by games** shows the four Xbox controller slots the way games read
  them: which one holds the DS4Windows virtual controller (and which controller feeds it), the
  buttons, sticks and triggers live, and a rumble test that goes back through DS4Windows to the
  controller. A slot marked "Not from DS4Windows" is a real Xbox controller or another program's
  virtual one.
- **Utils → Control Panel** opens the Windows game controllers panel.
- After a resume from sleep or a driver update, DS4Windows retries starting until ViGEmBus is
  ready. If it gave up, click **Start** again.

## Games see two controllers (double input)

The game sees both the real controller and the virtual one. Either:

- install **HidHide** (Settings → Drivers → **Controller/Driver Setup**), which hides the real
  controller from every program except DS4Windows, or
- turn on **Hide DS4 Controller** in Settings → Controllers (exclusive mode). Programs that
  already use the controller must be closed first.

## Steam remaps the controller or the mouse moves on its own

Steam Input takes over the virtual Xbox controller and maps it to mouse and keyboard on the
desktop. In Steam's controller settings, turn off Steam Input for PlayStation and Xbox
controllers (called *PlayStation / Xbox Configuration Support* in older Steam versions). You can
also turn Steam Input off per game, in the game's **Properties → Controller**.

## Bluetooth lag or disconnections

- Use the Microsoft Bluetooth stack; vendor stacks (CSR, Toshiba) are not supported.
- Keep the Bluetooth adapter away from USB 3.0 ports and devices, which interfere with 2.4 GHz
  radios. A short USB extension cable often helps.
- Turn on **Flash Lightbar at High Latency** to see when the link degrades, and hover the
  controller ID in the **Controllers** tab to read the current input delay.
- Unchecking **Enable Output data to DS4** in the **Other** tab of the profile can reduce latency, but
  disables the lightbar and rumble.

## A game ignores the controller while DS4Windows runs

A few games block controller input when they detect `DS4Windows.exe`. Set a **Custom Exe Name**
in Settings → Advanced, then rename `DS4Windows.exe` to that name (without `.exe`).

## The update does not install

- A **portable copy** cannot update itself: the release page opens, download the new zip from
  there.
- For an installed copy, the update refuses an installer whose checksum is not in the release's
  `SHA256SUMS.txt`, and opens the release page instead. The message explains why.
- The log of the silent install is in `%TEMP%\DS4Windows_update\install.log`.
- You can always install the new `Setup.exe` by hand over the current version: your profiles
  are kept.

## Settings are lost or saved in two places

- If DS4Windows finds settings both next to `DS4Windows.exe` and in `%APPDATA%\DS4Windows`, it
  shows **Multiple save locations detected** and asks which one to keep. Check **Don't Delete
  the other settings yet** if you are not sure.
- A portable copy in a folder that needs administrator rights, such as `C:\Program Files`,
  cannot save its settings next to the program: choose **Appdata**, or move the folder.
- Settings are saved when you leave the Settings tab and when DS4Windows closes. If another
  program locks a file (antivirus, cloud sync), the error is written to the log instead of
  crashing.

## Still stuck?

Open an issue as described in [CONTRIBUTING.md](../CONTRIBUTING.md#reporting-a-bug), and
attach `ds4windows_log.txt`. Turning on **Enable verbose log** in **Device Options** before
reproducing the problem adds details about the connected controllers.
