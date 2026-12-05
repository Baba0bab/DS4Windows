# User guide

A tour of the DS4Windows window, tab by tab. If DS4Windows is not installed yet, start with the
[installation guide](installation.md).

- [The main window and the tray icon](#the-main-window-and-the-tray-icon)
- [Controllers](#controllers)
- [Profiles](#profiles)
- [The profile editor](#the-profile-editor)
- [Auto Profiles](#auto-profiles)
- [Output Slots](#output-slots)
- [Settings](#settings)
- [Log](#log)

## The main window and the tray icon

- **Start / Stop** starts or stops the service that reads the controllers and
  drives the virtual controllers. While it is stopped, games only see the real controllers.
- **Hotkeys/About** lists the built-in shortcuts and the version.
- DS4Windows lives in the notification area (system tray). A **single left click** on its icon
  opens the window, or minimizes it when it is already open. A right click opens a menu to start
  or stop the service, change the profile of a controller, or exit.

Hovering an option in the interface shows a tooltip explaining it.

## Controllers

Lists the connected controllers, up to 8:

| Column | Meaning |
|---|---|
| **#** / **ID** | Slot number and controller ID (its MAC address). Hover the ID to see the current input delay |
| **Status** | Connection type: USB, Bluetooth, Sony Wireless Adapter… |
| **Battery** | Battery level, and whether it is charging |
| **Selected Profile** | Profile used by this controller. Pick another one in the list, or **New Profile** |
| **Edit** | Opens the selected profile in the profile editor |
| **Link Profile/ID** | Remembers the profile for this controller ID, so it is used again on the next connection. Useful with several controllers |

## Profiles

A profile holds every setting of a controller: mappings, deadzones, lightbar, gyro, output
type… The **Profiles** tab lets you create (**New**), **Edit**, **Delete**, **Rename**,
**Duplicate**, **Import** and **Export** profiles. Exported profiles are plain `.xml` files you can
share.

When you create a profile, DS4Windows asks for a **preset** and the **output controller**. Choose
the output from what the game expects:

| You want to… | Output |
|---|---|
| Play a game that only supports Xbox (XInput) controllers | **Xbox 360** |
| Get PlayStation button icons, lightbar or touchpad support in a game that supports the DualShock 4 | **DualShock 4** |
| Use the gyro in PS Remote Play or an emulator through a Switch Pro / Joy-Con | **DualShock 4**, with gyro passthrough |

## The profile editor

The editor opens when you edit or create a profile. Click **Save** to keep your changes.

| Tab | What you set there |
|---|---|
| **Controls** | Click a button, stick or trigger on the controller picture (or in the list) to map it to another button, a key, a mouse action, a macro or nothing. A shift modifier gives each control a second mapping |
| **Axis Config** | Deadzones, anti-deadzones, max zones, sensitivity, response curves and output modes for the sticks and triggers (normal, flick stick, mouse…) |
| **Lightbar** | Lightbar color, battery color, rainbow mode, flashing at low battery, or passthrough of the game's color |
| **Touchpad** | Use the touchpad as a mouse, as controls (regions as buttons), as a mouse joystick, an absolute mouse, or pass it through |
| **Gyro** | Use the motion sensor as controls, a mouse, a mouse joystick, directional swipes, or pass it through; calibration and smoothing |
| **Other** | Output controller, rumble strength, polling rate, idle disconnect, launch a program with the profile… |
| **Special Actions** | Actions triggered by a button combination: press keys, run a macro, launch a program, load another profile, disconnect Bluetooth, check the battery, calibrate the gyro… |
| **Controller Readings** | Live view of the sticks, triggers, gyro and input delay of the connected controller, to tune deadzones. Click an input to jump to its mapping |

## Auto Profiles

Switches profile automatically when a given program or window gets the focus.

1. Click **Add Programs** and pick **Add Start Menu Programs**, **Add Steam Games**,
   **Add Directory** or **Browse for Other Programs**.
2. Select an entry, choose a profile for each controller, and click **Save**.
3. Optionally, match the window title instead of, or in addition to, the program path.

With **Revert to default profile on unknown**, the default profile is loaded again when the
focus moves to a program that has no rule.

Paths and titles accept simple patterns: `^ABC` matches the beginning, `ABC$` the end and
`*ABC` anything that contains `ABC`.

## Output Slots

Shows which virtual controller is plugged in each of the 8 output slots. You can select a slot
and virtually plug or unplug its controller, or keep a slot reserved as an Xbox 360 or
DualShock 4 controller even when no real controller is connected, so games do not lose it.

## Settings

The Settings tab is organized in sections. The page adapts its number of columns to the window
width.

### Application

| Option | Effect |
|---|---|
| **Run At Startup** | Starts DS4Windows when you log in. **Program** uses a shortcut in the Windows Startup folder with normal rights. **Task** uses a scheduled task with administrator rights and no UAC prompt (creating it requires running DS4Windows as administrator) |
| **Start Minimized** | Starts hidden in the tray |
| **Minimize to Taskbar** | Minimizes to the taskbar instead of the tray |
| **Close Minimizes** | The close button minimizes instead of exiting |
| **Check for updates at DS4Windows startup** / **Check every** | Automatic update check, and the minimum delay between two checks. See [Updates](installation.md#updates) |
| **Check for updates now** | Checks right away, even when the automatic check is off |
| **Process priority** | Windows priority of DS4Windows. Higher can reduce input delay on a busy PC. Avoid RealTime |

### Controllers

| Option | Effect |
|---|---|
| **Hide DS4 Controller** | Opens the controllers in exclusive mode, so games only see the virtual controller. Close programs already using the controller (Steam, browser) first |
| **Swipe Touchpad To Switch Profiles** | Swipe on the touchpad to change profile |
| **Disconnect from BT when Stopping** | Turns off Bluetooth controllers when the service stops. Charging controllers stay on |
| **Flash Lightbar at High Latency** | Flashes the lightbar red when the input delay reaches the given value in milliseconds. Useful to spot a weak Bluetooth link |
| **Quick Charge** | Disconnects the Bluetooth connection when the controller is plugged in with a USB cable |
| **Abs Display Monitor** | Screen used by the absolute mouse modes |
| **Device Options** | Options per controller type: which controllers are supported, LED behavior, Joy-Con pairing, Moonlight virtual controller support ([details](moonlight-support.md)) |

### Drivers

State of ViGEmBus and HidHide, with **Controller/Driver Setup** to install or update them,
**HidHide Configuration Client**, and **Open Device Manager** when several ViGEmBus buses are
installed. The colors are explained in [Drivers](installation.md#drivers).

### Interface

**Show Notifications** (none, warnings only, all), **Display profile switch notification**,
**Icon Choice** for the tray icon (default, colored, white, black, or battery level),
**App Theme** (default follows the Windows app mode, light or dark), and the interface
**language** (applied after restarting DS4Windows).

### Utils

Shortcuts to the **Profile Folder** and **Program Folder**, the Windows game controllers
**Control Panel** (`joy.cpl`), **Controllers seen by games**, a link to the **gamepad-tester.com**
website, and the **Changelog**.

**Controllers seen by games** reads the four Xbox controller slots the same way games do (through
XInput, the Windows interface for Xbox controllers). For each slot it shows who owns it (a
DS4Windows virtual controller and the controller that feeds it, or another device), the device
type and battery, and the buttons, sticks and triggers live, including the Guide button. **Strong
motor** and **Weak motor** make the slot vibrate for a moment, as a game would: for a DS4Windows
virtual controller this tests the whole rumble path down to the real controller. There are only
four slots, so games cannot see a fifth Xbox 360 controller.

### External OSC Control & Monitoring

- **Enable Control Server**: other programs can drive the controllers with OSC messages
  (`/ds4windows/<controller>/…`) sent to the given UDP port.
- **Interpret Monitoring Messages**: also accepts the monitoring messages
  (`/ds4windows/monitor/…`) as commands, so one DS4Windows can mirror another.
- **Enable Monitoring Service**: sends the state of the controllers (buttons, sticks, triggers,
  battery, connection) as OSC messages to the given address and port.

### UDP Server

Shares the controllers, motion sensors included, with emulators that support the DSU (Cemuhook)
protocol, such as Cemu or Dolphin. Set the address and port the server listens on, and
optionally **Use Smoothing** (1€ filter) to reduce gyro jitter.

### Advanced

- **Use custom Steam Folder**: the Steam folder scanned by **Add Steam Games** in Auto Profiles,
  when Steam is not in its default folder.
- **Custom Exe Name**: some games ignore controller input when they see `DS4Windows.exe`
  running. Give the executable another name here (without `.exe`) and rename the file to match.

## Log

Lists what DS4Windows did: controllers found, profiles loaded, errors. **Export** saves the list
to a file and **Clear** empties it. The same messages are written to
`Logs\ds4windows_log.txt` in the [settings folder](installation.md#where-your-settings-are-stored).
Attach that file to bug reports.
