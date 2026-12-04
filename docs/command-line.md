# Command line

`DS4Windows.exe` accepts a few start options, and can send commands to a DS4Windows that is
already running. This is handy for scripts, launchers, Stream Deck buttons or scheduled tasks.

- [Start options](#start-options)
- [Controlling a running DS4Windows](#controlling-a-running-ds4windows)
- [Commands](#commands)
- [Queries](#queries)
- [Examples](#examples)

## Start options

| Option | Effect |
|---|---|
| `-m` | Start minimized to the notification area |
| `-stop` | Open DS4Windows without starting the service; click **Start** when you want it |
| `-driverinstall` | Open the driver setup window (ViGEmBus, HidHide) and exit when it closes |
| `-virtualkbm <handler>` | Choose how keyboard and mouse output is sent: `sendinput` (Windows `SendInput`), `fakerinput` (the FakerInput driver) or `default` (FakerInput if installed, otherwise `SendInput`) |
| `-command <command>` | Send a command to the running DS4Windows, then exit. See below |

DS4Windows also uses some internal options (`runtask`, `write-task`, `delete-task`,
`re-enabledevice`, `device-helper`) to start itself through a scheduled task or as an elevated
helper. They are not meant to be used by hand.

## Controlling a running DS4Windows

```powershell
& "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe" -command <command>
```

Use the path of your own copy: `C:\Program Files\DS4Windows` for an all-users install, or the
folder of a portable copy.

- Commands are **not case-sensitive** and their parts are separated by dots.
- Controller and slot numbers start at **1**.
- A command is 4 to 256 characters long.
- If DS4Windows is not running, the command does nothing.

## Commands

| Command | Effect |
|---|---|
| `Start` | Start the service if it is stopped |
| `Stop` | Stop the service if it is running |
| `Cycle` | Start the service if it is stopped, stop it otherwise |
| `Shutdown` | Stop the service and close DS4Windows cleanly |
| `Disconnect` | Disconnect every wireless controller |
| `Disconnect.<n>` | Disconnect wireless controller `<n>` |
| `ChangeLedColor.<n>.<r>.<g>.<b>` | Set the lightbar color of controller `<n>` (values 0 to 255) |
| `LoadProfile.<n>.<profile>` | Load a profile on controller `<n>` and make it its selected profile |
| `LoadTempProfile.<n>.<profile>` | Load a profile on controller `<n>` temporarily, without changing its selected profile |
| `OutputSlot.<n>.Unplug` | Unplug the virtual controller of output slot `<n>` |
| `OutputSlot.<n>.PlugDS4` | Plug a virtual DualShock 4 in output slot `<n>` |
| `OutputSlot.<n>.PlugX360` | Plug a virtual Xbox 360 controller in output slot `<n>` |

`<profile>` is the profile name as shown in the **Profiles** tab, without `.xml`. Because dots
separate the parts of a command, a profile whose name contains a dot cannot be loaded this way.

## Queries

`Query.<n>.<property>` prints a value about controller `<n>` on the standard output.

| Property | Value |
|---|---|
| `ProfileName` | Active profile, or the temporary profile if one is loaded |
| `OutContType` | Output controller type set in the profile |
| `ActiveOutDevType` | Virtual controller type currently plugged |
| `UseDInputOnly` | `True` when the controller has no virtual controller |
| `DeviceVidPid` | Vendor and product IDs, for example `VID=0x054C, PID=0x09CC` |
| `DevicePath` | Windows device path |
| `MacAddress` | Controller ID |
| `DisplayName` | Controller name |
| `ConnType` | Connection type (`USB`, `BT`, `SONYWA`) |
| `ExclusiveStatus` | Whether the controller is opened in exclusive mode |
| `Battery` | Battery level, in percent |
| `Charging` | `True` while charging |
| `OutputSlotType` | Type of the virtual controller in output slot `<n>` |
| `OutputSlotPermanentType` | Permanent type reserved for output slot `<n>` |
| `OutputSlotAttachedStatus` | Whether output slot `<n>` is attached |
| `OutputSlotInputBound` | Whether output slot `<n>` is bound to a real controller |
| `AppRunning` | `True` when the service is started (`<n>` must still be a valid number) |

Properties about a controller return an empty value when no controller uses that number.

`DS4Windows.exe` is a Windows application, so the shell only waits for it and captures the
answer when its output is piped or redirected. In PowerShell:

```powershell
$battery = & "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe" -command Query.1.Battery | Out-String
```

## Examples

Start DS4Windows minimized with the service stopped:

```powershell
& "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe" -m -stop
```

Load the `Racing` profile on the first controller before starting a game, then go back to the
selected profile:

```powershell
$ds4 = "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe"
& $ds4 -command LoadTempProfile.1.Racing
Start-Process "C:\Games\MyRacingGame\game.exe" -Wait
& $ds4 -command LoadProfile.1.Default
```

Turn the lightbar of controller 2 red:

```powershell
& "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe" -command ChangeLedColor.2.255.0.0
```

Close DS4Windows from a script, for example before updating it by hand:

```powershell
& "$env:LOCALAPPDATA\Programs\DS4Windows\DS4Windows.exe" -command Shutdown
```
