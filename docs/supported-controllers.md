# Supported controllers

DS4Windows recognizes controllers by their USB vendor and product IDs (VID/PID). The list
below is the one built into this version. **First-party controllers are strongly recommended**:
cheap clones often report the IDs of a real controller but do not behave like one, and may not
work at all.

- [Sony](#sony)
- [Nintendo](#nintendo)
- [GameCube controllers](#gamecube-controllers)
- [Third-party PS4 controllers](#third-party-ps4-controllers)
- [Connection methods](#connection-methods)
- [Device Options](#device-options)

## Sony

| Controller | VID:PID | Notes |
|---|---|---|
| DualShock 4 v1 (CUH-ZCT1) | `054C:05C4` | USB and Bluetooth |
| DualShock 4 v2 (CUH-ZCT2) | `054C:09CC` | USB and Bluetooth |
| Sony DualShock 4 USB Wireless Adapter | `054C:0BA0` | |
| DualSense | `054C:0CE6` | USB and Bluetooth. Rumble mode and power level are set in the profile |
| DualSense Edge | `054C:0DF2` | USB and Bluetooth |
| DualShock 3 | `054C:0268` | Needs the [DsHidMini](https://github.com/nefarius/DsHidMini) driver in SXS mode, or the Sony Sixaxis driver |
| DualShock 3 (DS4 emulation) | `7331:0001` | DsHidMini in DS4Windows mode |

## Nintendo

| Controller | VID:PID | Notes |
|---|---|---|
| Switch Pro Controller | `057E:2009` | USB and Bluetooth |
| Joy-Con (L) | `057E:2006` | Bluetooth. Can be used alone or joined with a right Joy-Con |
| Joy-Con (R) | `057E:2007` | Bluetooth. Can be used alone or joined with a left Joy-Con |
| Joy-Con charging grip | `057E:200E` | USB |

How a pair of Joy-Con is combined is set in **Settings → Device Options**.

## GameCube controllers

GameCube controllers work through a **GameCube controller adapter in PC mode**: Mayflash
adapters and the compatible models that report `0079:1846`. Each port of the adapter is a
separate controller in DS4Windows, named *GameCube Adapter (port N)*.

| Adapter | VID:PID | Notes |
|---|---|---|
| GameCube adapter, PC mode | `0079:1846` | Set the adapter's switch to **PC**. Support is off by default: turn on **GameCube Adapter Support** in **Device Options** |

- **Ports**: empty ports are ignored. A controller plugged in a port shows up after about a second,
  and disappears when it is unplugged.
- **Buttons**: A, B, X and Y keep their meaning (A on Xbox A, B on Xbox B…), Z is the right
  shoulder button (RB), Start is Start. L and R are analog triggers; their click at the end of
  the travel counts as fully pressed. There is no left shoulder button, Back or Guide: map one
  in the profile if a game needs it.
- **Sticks**: the rest position is taken when the controller is found, so do not touch the sticks
  and triggers while plugging it in. Hold **X + Y + Start** for 3 seconds to take the current
  position as the rest position again, as on a GameCube.
- **Rumble** needs both USB cables of the adapter: the second one powers the motors.
- Games also see the adapter itself as a DirectInput controller. To avoid double input, hide it
  with HidHide, like any other controller.
- The Wii U / Switch mode of these adapters (`057E:0337`) is not supported: it needs a WinUSB
  driver and is not a HID device.

## Third-party PS4 controllers

These controllers behave like a DualShock 4. Many of them lack some hardware (touchpad,
gyro, lightbar, battery reading), so the matching features are simply unavailable.

| Brand | Models |
|---|---|
| Astro | C40 (uninstall the Astro XInput driver to use it) |
| Brook | Mars controller (DS4 mode) |
| CronusMax | PS4 output mode |
| Gamo2 | Divaller |
| Gioteck | VX4 |
| Hori | PS4 Mini, Fighting Commander, Horipad 4 FPS, Horipad FPS Plus, Mini Hatsune Miku FT, Taiko controller |
| Nacon | Revolution Pro v1, v2 and v3, Revolution Unlimited Pro, Revolution Infinite |
| Playmax | Wired controller (PS4) |
| PowerA | FUSION Wired Fightpad for PS4 |
| Razer | Raiju PS4, Raiju Tournament Edition (USB and Bluetooth), Raiju Ultimate Edition (USB and Bluetooth), Raion Fightpad |
| Scuf | Vantage |
| SnakeByte | Game:Pad 4S |
| Steel Play | MetalTech |
| Thrustmaster | eSwap Pro |
| Others | Armor 3 Level Up Cobra, PS4 Fun Controller, Warrior Joypad JS083 |

If a third-party DS4 controller connects but rumble or the lightbar do not work, try the
**Copycat** option in **Device Options**: it changes some flags for non-Sony DS4 controllers.

Your controller is not listed? The VID and PID are visible in Device Manager (device properties,
**Details** tab, **Hardware Ids**). Open an issue with the controller model and these IDs, see
[CONTRIBUTING.md](../CONTRIBUTING.md#asking-for-a-new-controller).

## Connection methods

| Method | Notes |
|---|---|
| USB cable | The most reliable. Use a data cable: some cables only charge |
| Bluetooth | Use the **Microsoft Bluetooth stack**, built in or with a standard USB adapter. Vendor stacks such as CSR/Toshiba do not work with the DualShock 4, even when the adapter itself works with the Microsoft stack |
| Sony Wireless Adapter | Plug and play for DualShock 4 |

To pair over Bluetooth, open Windows Settings → **Bluetooth & devices** → **Add device** →
**Bluetooth**, then hold:

- **PS + Share** on a DualShock 4,
- **PS + Create** on a DualSense,
- the **sync** button on a Switch Pro Controller or Joy-Con,

until the light flashes quickly, and pick the controller in the list.

> [!TIP]
> If Bluetooth feels laggy, try another USB port for the adapter (a USB 2.0 port or a short
> extension away from USB 3.0 ports helps), and turn on **Flash Lightbar at High Latency** to see
> when the link degrades. Unchecking **Enable Output data to DS4** in the **Other** tab of the profile
> can also reduce latency, but disables the lightbar and rumble.

## Device Options

**Settings → Controllers → Device Options** lets you, per controller family:

- turn support on or off, for example to leave Switch controllers to another program,
- set LED behavior (DualSense player and mute LEDs, Switch Pro home LED),
- set how Joy-Con are linked (used separately or joined as one controller),
- turn on verbose logging when a controller connects, useful for bug reports,
- enable [Moonlight virtual controller support](moonlight-support.md).
