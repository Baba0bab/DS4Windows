/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using DS4Windows.InputDevices;

namespace DS4Windows
{
    // VidPidFeatureSet feature bit-flags (the default in VidPidInfo is zero value = standard DS4 behavior):
    //
    // DefaultDS4 (zero value) = Standard DS4 compatible communication (as it has been in DS4Win app for years)
    // OnlyInputData0x01    = The incoming HID report data structure does NOT send 0x11 packet even in DS4 mode over BT connection. If this flag is set then accept "PC-friendly" 0x01 HID report data in BT just like how DS4 behaves in USB mode.
    // OnlyOutputData0x05   = Outgoing HID report write data structure does NOT support DS4 BT 0x11 data structure. Use only "USB type of" 0x05 data packets even in BT connections.
    // NoOutputData         = Gamepad doesn't support lightbar and rumble data writing at all. DS4Win app does not try to write out anything to gamepad.
    // NoBatteryReading     = Gamepad doesn't send battery readings in the same format than DS4 gamepad (DS4Win app reports always 0% and starts to blink lightbar). Skip reading a battery fields and report fixed 99% battery level to avoid "low battery" LED flashes.
    // NoGyroCalib          = Gamepad doesn't support or need gyro calibration routines. Skip gyro calibration if this flag is set. Some gamepad do have gyro, but don't support calibration or gyro sensors are missing.
    // MonitorAudio         = Attempt to read volume levels for Gamepad headphone jack sink in Windows. Only with USB or SONYWA connections
    // VendorDefinedDevice  = Accept the gamepad VID/PID even when it would be shown as vendor defined HID device on Windows (fex DS3 over DsMiniHid gamepad may have vendor defined HID type)
    //
    [Flags]
    public enum VidPidFeatureSet : ushort { DefaultDS4 = 0, OnlyInputData0x01 = 1, OnlyOutputData0x05 = 2, NoOutputData = 4, NoBatteryReading = 8, NoGyroCalib = 16, MonitorAudio = 32, VendorDefinedDevice = 64 };

    public class VidPidInfo
    {
        public readonly int vid;
        public readonly int pid;
        public readonly string name;
        public readonly InputDeviceType inputDevType;
        public readonly VidPidFeatureSet featureSet;
        public CheckConnectionDelegate checkConnection;
        internal VidPidInfo(int vid, int pid, string name = "Generic DS4", InputDeviceType inputDevType = InputDeviceType.DS4,
            VidPidFeatureSet featureSet = VidPidFeatureSet.DefaultDS4, CheckConnectionDelegate checkConnection = null)
        {
            this.vid = vid;
            this.pid = pid;
            this.name = name;
            this.inputDevType = inputDevType;
            this.featureSet = featureSet;

            if (checkConnection == null)
            {
                this.checkConnection = DS4Device.HidConnectionType;
            }
            else
            {
                this.checkConnection = checkConnection;
            }
        }
    }

    public enum ElevatedOperation
    {
        // Disable then enable the HID interface of a device that is running
        ReEnable,
        // Enable a device that is disabled
        Enable,
        // Disable then enable a device node whatever its state
        Restart,
    }

    public class RequestElevationArgs : EventArgs
    {
        public const int STATUS_SUCCESS = 0;
        public const int STATUS_INIT_FAILURE = -1;
        private int statusCode = STATUS_INIT_FAILURE;
        private string instanceId;
        public int StatusCode
        {
            get => statusCode;
            set => statusCode = value;
        }
        public string InstanceId { get => instanceId; }
        /// <summary>
        /// What the elevated helper should do with the device
        /// </summary>
        public ElevatedOperation Operation { get; set; } = ElevatedOperation.ReEnable;

        public RequestElevationArgs(string instanceId)
        {
            this.instanceId = instanceId;
        }
    }

    public delegate void RequestElevationDelegate(RequestElevationArgs args);

    public class CheckVirtualInfo : EventArgs
    {
        private string deviceInstanceId;
        public string DeviceInstanceId
        {
            get => deviceInstanceId;
            set => deviceInstanceId = value;
        }

        private string propertyValue;
        public string PropertyValue { get => propertyValue; set => propertyValue = value; }

        public CheckVirtualInfo() : base()
        {
        }
    }

    public delegate CheckVirtualInfo CheckVirtualDelegate(string deviceInstanceId);
    public delegate ConnectionType CheckConnectionDelegate(HidDevice hidDevice);
    public delegate void PrepareInitDelegate(DS4Device device);
    public delegate bool CheckPendingDevice(HidDevice device, VidPidInfo vidPidInfo);

    public class DS4Devices
    {
        // (HID device path, DS4Device)
        private static Dictionary<string, DS4Device> Devices = new Dictionary<string, DS4Device>();
        // (MacAddress, DS4Device)
        private static Dictionary<string, DS4Device> serialDevices = new Dictionary<string, DS4Device>();
        private static HashSet<string> deviceSerials = new HashSet<string>();
        private static HashSet<string> DevicePaths = new HashSet<string>();
        // Keep instance of opened exclusive mode devices not in use (Charging while using BT connection)
        private static List<HidDevice> DisabledDevices = new List<HidDevice>();
        private static Stopwatch sw = new Stopwatch();
        private const int ENABLE_ATTEMPTS = 3;

        // Controller health check state. Only touched while holding healthLock
        private static readonly object healthLock = new object();
        private const int NODE_RECOVERY_COOLDOWN_SECONDS = 30;
        private const int BLUETOOTH_WITHOUT_HID_GRACE_SECONDS = 10;
        // Last time a problem node was fixed, per "instance id#problem"
        private static readonly Dictionary<string, DateTime> nodeRecoveryAttempts =
            new Dictionary<string, DateTime>();
        // Problems already written to the log, so a periodic check does not repeat them
        private static readonly HashSet<string> reportedNodeIssues = new HashSet<string>();
        // First time a connected Bluetooth controller was seen without a HID device, per address
        private static readonly Dictionary<string, DateTime> bluetoothWithoutHidSince =
            new Dictionary<string, DateTime>();
        private static readonly HashSet<string> reportedBluetoothIssues = new HashSet<string>();

        // Result of the last scan. Interfaces that were examined and deliberately not used
        // (virtual device, disabled type, not a gamepad) are not worth rescanning
        private static HashSet<string> ignoredPaths = new HashSet<string>();
        // Ports of a GameCube adapter with no controller plugged in. Plugging a controller
        // in a port sends no device change event, so these are polled instead
        private static HashSet<string> emptyGameCubePorts = new HashSet<string>();
        // Summary line of the last scan that was logged
        private static string lastScanSummary = null;
        public static event RequestElevationDelegate RequestElevation;
        public static PrepareInitDelegate PrepareDS4Init = null;
        public static PrepareInitDelegate PostDS4Init = null;
        public static CheckPendingDevice PreparePendingDevice = null;
        public static bool isExclusiveMode = false;
        internal const int SONY_VID = 0x054C;
        internal const int RAZER_VID = 0x1532;
        internal const int NACON_VID = 0x146B;
        internal const int HORI_VID = 0x0F0D;
        internal const int NINTENDO_VENDOR_ID = 0x57e;
        internal const int SWITCH_PRO_PRODUCT_ID = 0x2009;
        internal const int JOYCON_L_PRODUCT_ID = 0x2006;
        internal const int JOYCON_R_PRODUCT_ID = 0x2007;
        internal const int JOYCON_CHARGING_GRIP_PRODUCT_ID = 0x200E;

        // https://support.steampowered.com/kb_article.php?ref=5199-TOKV-4426&l=english web site has a list of other PS4 compatible device VID/PID values and brand names. 
        // However, not all those are guaranteed to work with DS4Windows app so support is added case by case when users of DS4Windows app tests non-official DS4 gamepads.

        private static VidPidInfo[] knownDevices =
        {
            new VidPidInfo(SONY_VID, 0xBA0, "Sony WA", InputDeviceType.DS4),
            new VidPidInfo(SONY_VID, 0x5C4, "DS4 v.1"),
            new VidPidInfo(SONY_VID, 0x09CC, "DS4 v.2", InputDeviceType.DS4),
            new VidPidInfo(SONY_VID, 0x0CE6, "DualSense", InputDeviceType.DualSense, VidPidFeatureSet.DefaultDS4, DualSenseDevice.DetermineConnectionType),
            new VidPidInfo(SONY_VID, 0x0DF2, "DualSense Edge", InputDeviceType.DualSense, VidPidFeatureSet.DefaultDS4, DualSenseDevice.DetermineConnectionType),
            new VidPidInfo(RAZER_VID, 0x1000, "Razer Raiju PS4"),
            new VidPidInfo(RAZER_VID, 0x1100, "Razer Raion Fightpad PS4", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib),
            new VidPidInfo(NACON_VID, 0x0D01, "Nacon Revol Pro v.1", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Nacon Revolution Pro v1 and v2 doesn't support DS4 gyro calibration routines
            new VidPidInfo(NACON_VID, 0x0D02, "Nacon Revol Pro v.2", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib),
            new VidPidInfo(HORI_VID, 0x00EE, "Hori PS4 Mini", InputDeviceType.DS4, VidPidFeatureSet.NoOutputData | VidPidFeatureSet.NoBatteryReading | VidPidFeatureSet.NoGyroCalib),  // Hori PS4 Mini Wired Gamepad
            new VidPidInfo(0x7545, 0x0104, "Armor 3 LU Cobra"), // Armor 3 Level Up Cobra
            new VidPidInfo(0x2E95, 0x7725, "Scuf Vantage"), // Scuf Vantage gamepad
            new VidPidInfo(0x11C0, 0x4001, "PS4 Fun"), // PS4 Fun Controller
            new VidPidInfo(0x0C12, 0x0E20, "Brook Mars Controller"), // Brook Mars controller (wired) with DS4 mode
            new VidPidInfo(RAZER_VID, 0x1007, "Razer Raiju TE"), // Razer Raiju Tournament Edition (wired)
            new VidPidInfo(RAZER_VID, 0x100A, "Razer Raiju TE BT", InputDeviceType.DS4, VidPidFeatureSet.OnlyInputData0x01 | VidPidFeatureSet.OnlyOutputData0x05 | VidPidFeatureSet.NoBatteryReading | VidPidFeatureSet.NoGyroCalib), // Razer Raiju Tournament Edition (BT). Incoming report data is in "ds4 USB format" (32 bytes) in BT. Also, WriteOutput uses "usb" data packet type in BT.
            new VidPidInfo(RAZER_VID, 0x1004, "Razer Raiju UE USB"), // Razer Raiju Ultimate Edition (wired)
            new VidPidInfo(RAZER_VID, 0x1009, "Razer Raiju UE BT", InputDeviceType.DS4, VidPidFeatureSet.OnlyInputData0x01 | VidPidFeatureSet.OnlyOutputData0x05 | VidPidFeatureSet.NoBatteryReading | VidPidFeatureSet.NoGyroCalib), // Razer Raiju Ultimate Edition (BT)
            new VidPidInfo(SONY_VID, 0x05C5, "CronusMax (PS4 Mode)"), // CronusMax (PS4 Output Mode)
            new VidPidInfo(0x0C12, 0x57AB, "Warrior Joypad JS083", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Warrior Joypad JS083 (wired). Custom lightbar color doesn't work, but everything else works OK (except touchpad and gyro because the gamepad doesnt have those).
            new VidPidInfo(0x0C12, 0x0E16, "Steel Play MetalTech"), // Steel Play Metaltech P4 (wired)
            new VidPidInfo(NACON_VID, 0x0D08, "Nacon Revol U Pro"), // Nacon Revolution Unlimited Pro
            new VidPidInfo(NACON_VID, 0x0D10, "Nacon Revol Infinite"), // Nacon Revolution Infinite (sometimes known as Revol Unlimited Pro v2?). Touchpad, gyro, rumble, "led indicator" lightbar.
            new VidPidInfo(HORI_VID, 0x0084, "Hori Fighting Cmd"), // Hori Fighting Commander (special kind of gamepad without touchpad or sticks. There is a hardware switch to alter d-pad type between dpad and LS/RS)
            new VidPidInfo(NACON_VID, 0x0D13, "Nacon Revol Pro v.3"),
            new VidPidInfo(HORI_VID, 0x0055, "Horipad 4 FPS", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Horipad 4 FPS (wired only.)
            new VidPidInfo(HORI_VID, 0x0066, "Horipad FPS Plus", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Horipad FPS Plus (wired only. No light bar, rumble and Gyro/Accel sensor. Cannot Hide "HID-compliant vendor-defined device" in USB Composite Device. Other feature works fine.)
            new VidPidInfo(0x9886, 0x0025, "Astro C40", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Astro C40 (wired and BT. Works if Astro specific xinput drivers haven't been installed. Uninstall those to use the pad as dinput device)
            new VidPidInfo(0x0E8F, 0x1114, "Gamo2 Divaller", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Gamo2 Divaller (wired only. Light bar not controllable. No touchpad, gyro or rumble)
            new VidPidInfo(HORI_VID, 0x0101, "Hori Mini Hatsune Miku FT", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Hori Mini Hatsune Miku FT (wired only. No light bar, gyro or rumble)
            new VidPidInfo(HORI_VID, 0x00C9, "Hori Taiko Controller",  InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // Hori Taiko Controller (wired only. No light bar, touchpad, gyro, rumble, sticks or triggers)
            new VidPidInfo(0x0C12, 0x1E1C, "SnakeByte Game:Pad 4S", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib | VidPidFeatureSet.NoBatteryReading), // SnakeByte Gamepad for PS4 (wired only. No gyro. No light bar). If it doesn't work then try the latest gamepad firmware from https://mysnakebyte.com/
            new VidPidInfo(NINTENDO_VENDOR_ID, SWITCH_PRO_PRODUCT_ID, "Switch Pro", InputDeviceType.SwitchPro, VidPidFeatureSet.DefaultDS4, checkConnection: SwitchProDevice.DetermineConnectionType),
            new VidPidInfo(NINTENDO_VENDOR_ID, JOYCON_L_PRODUCT_ID, "JoyCon (L)", InputDeviceType.JoyConL, VidPidFeatureSet.DefaultDS4, checkConnection: JoyConDevice.DetermineConnectionType),
            new VidPidInfo(NINTENDO_VENDOR_ID, JOYCON_R_PRODUCT_ID, "JoyCon (R)", InputDeviceType.JoyConR, VidPidFeatureSet.DefaultDS4, checkConnection: JoyConDevice.DetermineConnectionType),
            new VidPidInfo(NINTENDO_VENDOR_ID, JOYCON_CHARGING_GRIP_PRODUCT_ID, "JoyCon (Grip)", InputDeviceType.JoyConGrip, VidPidFeatureSet.DefaultDS4, checkConnection: JoyConDevice.DetermineConnectionType),
            new VidPidInfo(0x7545, 0x1122, "Gioteck VX4", InputDeviceType.DS4), // Gioteck VX4 (no real lightbar, only some RGB leds)
            new VidPidInfo(0x7331, 0x0001, "DualShock 3 (DS4 Emulation)", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib | VidPidFeatureSet.VendorDefinedDevice), // Sony DualShock 3 using DsHidMini driver. DsHidMini uses vendor-defined HID device type when it's emulating DS3 using DS4 button layout
            new VidPidInfo(0x20D6, 0x792A, "PowerA FUSION Wired Fightpad for PS4", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib), // No lightbar, gyro, or sticks
            new VidPidInfo(0x044F, 0xD00E, "Thrustmaster eSwap Pro", InputDeviceType.DS4, VidPidFeatureSet.NoGyroCalib | VidPidFeatureSet.NoBatteryReading), // Thrustmaster eSwap Pro (wired only. No lightbar or gyro)
            new VidPidInfo(0x054C, 0x0268, "DualShock 3 (SXS)", InputDeviceType.DS3, VidPidFeatureSet.DefaultDS4, checkConnection: DS3Device.DetermineConnectionType), // Sony DualShock 3 using DsHidMini driver (SXS) or Sony Sixaxis driver
            new VidPidInfo(0x0C12, 0x0E15, "Playmax Wired Controller (PS4)", InputDeviceType.DS4, VidPidFeatureSet.NoBatteryReading | VidPidFeatureSet.NoGyroCalib), // Generic PS4 Controller by Playmax (brand primarily in New Zealand). Standard Wired PS4 controller, no Gyro, no Lightbar, no Battery. There is a newer model but I'm not sure if it uses a different Vid or Pid yet.
            new VidPidInfo(GameCubeAdapterDevice.VENDOR_ID, GameCubeAdapterDevice.PRODUCT_ID, "GameCube Adapter", InputDeviceType.GameCube, VidPidFeatureSet.DefaultDS4, checkConnection: _ => ConnectionType.USB), // GameCube controller adapter in PC mode (Mayflash and compatible). One HID collection per port
        };


        private static bool detectNewControllers = true;
        private static long timestamp;
        private static bool DetectNewControllers
        {
            get => detectNewControllers;
            set
            {
                if (detectNewControllers) timestamp = Stopwatch.GetTimestamp();

                detectNewControllers = value;
            }
        }
        private static bool IsRealDS4(HidDevice hDevice)
        {
            if (!Global.UseMoonlight) return !Global.CheckIfVirtualDevice(hDevice.DevicePath);
            if (!Global.UseAdvancedMoonlight)
            {
                // this approach should work on most devices, but not on my pc for some reason
                if (hDevice.Attributes.VendorId == 1356 && hDevice.Attributes.ProductId == 1476) return true;
            }
            else
            {
                // all of this basically tries to add a 5 seconds cooldown when a new device is connected and moonlight
                // support is on to avoid getting 8 virtual connected devices from one physical one
                if (!DetectNewControllers)
                {
                    var curTimestamp = Stopwatch.GetTimestamp();
                    if (curTimestamp - timestamp > 5 * TimeSpan.TicksPerSecond) DetectNewControllers = true;
                }

                // Moonlight detection
                if (hDevice.Attributes.VendorId == 1356 && hDevice.Attributes.ProductId == 1476)
                {
                    if (DetectNewControllers)
                    {
                        DetectNewControllers = false;
                        return true;
                    }
                    return DetectNewControllers;
                }
            }
            return !Global.CheckIfVirtualDevice(hDevice.DevicePath);
        }

        // Enumerates ds4 controllers in the system
        public static void findControllers()
        {
            ScanReport report = new ScanReport();
            try
            {
                lock (Devices)
                {
                    ScanForControllers(report);
                }
            }
            catch (Exception ex)
            {
                // Callers carry on and the next scan tries again
                report.Errors++;
                AppLogger.LogToGui($"Controller scan failed: {ex.Message}", true);
            }

            LogScanSummary(report);
        }

        private static void ScanForControllers(ScanReport report)
        {
            // Every device is handled on its own so that a single misbehaving
            // HID interface cannot hide the controllers that come after it
            List<HidDevice> candidates = new List<HidDevice>();
            foreach (HidDevice device in HidDevices.EnumerateDS4(knownDevices, report))
            {
                try
                {
                    VidPidInfo metainfo = knownDevices.FirstOrDefault(x => x.vid == device.Attributes.VendorId &&
                        x.pid == device.Attributes.ProductId);
                    if (metainfo == null)
                    {
                        continue;
                    }

                    if (PreparePendingDevice != null && !PreparePendingDevice(device, metainfo))
                    {
                        report.SkippedBySetting++;
                        report.IgnoredPaths.Add(device.DevicePath);
                        continue;
                    }

                    if (!IsRealDS4(device))
                    {
                        report.SkippedVirtual++;
                        report.IgnoredPaths.Add(device.DevicePath);
                        continue;
                    }

                    candidates.Add(device);
                }
                catch (Exception ex)
                {
                    report.Errors++;
                    AppLogger.LogToGui($"Skipping HID device {device.DevicePath}: {ex.Message}", true);
                }
            }

            // Sort Bluetooth first in case USB is also connected on the same controller.
            List<HidDevice> tempList = candidates.OrderBy(GetConnectionTypeOrDefault).ToList();
            purgeHiddenExclusiveDevices();
            tempList.AddRange(DisabledDevices);

            foreach (HidDevice hDevice in tempList)
            {
                if (DevicePaths.Contains(hDevice.DevicePath))
                {
                    report.AlreadyTracked++;
                    continue;
                }

                try
                {
                    if (!TryOpenAndAddDevice(hDevice, report))
                    {
                        ReleaseUnusedDevice(hDevice);
                    }
                }
                catch (Exception ex)
                {
                    report.Errors++;
                    AppLogger.LogToGui($"Failed to initialize HID device {hDevice.DevicePath}: {ex.Message}", true);
                    ReleaseUnusedDevice(hDevice);
                }
            }

            ignoredPaths = report.IgnoredPaths;
            emptyGameCubePorts = new HashSet<string>(report.EmptyGameCubePorts);
        }

        private static ConnectionType GetConnectionTypeOrDefault(HidDevice device)
        {
            try
            {
                // Need VidPidInfo instance to get CheckConnectionDelegate and
                // check the connection type
                VidPidInfo metainfo = knownDevices.First(x => x.vid == device.Attributes.VendorId &&
                    x.pid == device.Attributes.ProductId);
                return metainfo.checkConnection(device);
            }
            catch (Exception)
            {
                return ConnectionType.USB;
            }
        }

        private static bool IsKnownVidPid(int vid, int pid)
        {
            return knownDevices.Any(x => x.vid == vid && x.pid == pid);
        }

        /// <summary>
        /// HID interfaces of a supported controller that DS4Windows is not using and
        /// has not decided to ignore. A scan is worth running when there are any
        /// </summary>
        public static List<string> GetUntrackedCandidatePaths()
        {
            HashSet<string> handled;
            lock (Devices)
            {
                handled = new HashSet<string>(DevicePaths);
                handled.UnionWith(ignoredPaths);
                foreach (HidDevice device in DisabledDevices)
                {
                    handled.Add(device.DevicePath);
                }
            }

            List<string> result = new List<string>();
            foreach (string path in HidDevices.EnumeratePaths())
            {
                if (ConnectionHelpers.TryParseVidPid(path, out int vid, out int pid) &&
                    IsKnownVidPid(vid, pid) && !handled.Contains(path))
                {
                    result.Add(path);
                }
            }

            return result;
        }

        /// <summary>
        /// Write one line describing the scan, only when it differs from the last
        /// one that was written. A periodic rescan therefore stays silent
        /// </summary>
        private static void LogScanSummary(ScanReport report)
        {
            List<OpenFailure> failures;
            List<OpenFailure> heldByUs;
            lock (Devices)
            {
                // Interfaces this process holds exclusively cannot be opened a second
                // time. That is expected: they are controllers already in use
                heldByUs = report.OpenFailures.Where(f => DevicePaths.Contains(f.Path) ||
                    DisabledDevices.Any(d => d.DevicePath == f.Path)).ToList();
                failures = report.OpenFailures.Except(heldByUs).ToList();
            }

            int supported = report.Supported + heldByUs.Count;
            int alreadyConnected = report.AlreadyTracked + heldByUs.Count;
            List<string> names = report.SupportedNames.Concat(heldByUs.Select(f => f.Name)).ToList();

            StringBuilder detail = new StringBuilder();
            detail.Append($", {supported} supported controller interface(s)");
            if (names.Count > 0)
            {
                detail.Append(" (").Append(string.Join(", ", names.Distinct())).Append(')');
            }

            if (report.Added > 0)
                detail.Append($", {report.Added} new: {string.Join(", ", report.AddedNames)}");
            if (alreadyConnected > 0)
                detail.Append($", {alreadyConnected} already connected");
            if (report.SkippedBySetting > 0)
                detail.Append($", {report.SkippedBySetting} skipped because this device type is turned off in the settings");
            if (report.SkippedVirtual > 0)
                detail.Append($", {report.SkippedVirtual} skipped as virtual device(s)");
            if (report.SkippedDuplicate > 0)
                detail.Append($", {report.SkippedDuplicate} skipped because the same controller is already connected another way");
            if (report.EmptyGameCubePorts.Count > 0)
                detail.Append($", {report.EmptyGameCubePorts.Count} empty GameCube adapter port(s)");
            if (report.AccessDenied.Count > 0)
                detail.Append($", {report.AccessDenied.Count} refused by Windows (access denied)");
            if (failures.Count > 0)
            {
                detail.Append($", {failures.Count} could not be opened, will retry: ");
                detail.Append(string.Join("; ", failures.Select(f =>
                    $"{f.Name} ({ConnectionHelpers.DescribeOpenError(f.Error)})")));
            }

            if (report.Errors > 0)
                detail.Append($", {report.Errors} error(s)");

            string summary = detail.ToString();
            lock (Devices)
            {
                if (summary == lastScanSummary)
                {
                    return;
                }

                lastScanSummary = summary;
            }

            AppLogger.LogToGui($"Controller scan: {report.HidInterfaces} HID interfaces{summary}",
                failures.Count > 0 || report.Errors > 0);
        }

        /// <summary>
        /// Close the handle of a device that was opened during a scan but not
        /// kept. Avoids leaking one handle per hotplug event (and keeping an
        /// exclusive lock on a device nobody uses)
        /// </summary>
        private static void ReleaseUnusedDevice(HidDevice hDevice)
        {
            if (hDevice.IsOpen && !DisabledDevices.Contains(hDevice) &&
                !Devices.ContainsKey(hDevice.DevicePath))
            {
                try
                {
                    hDevice.CloseDevice();
                }
                catch { }
            }
        }

        /// <summary>
        /// Open a HID device and register a new DS4Device instance for it
        /// </summary>
        /// <returns>True if the device is now in use (active or held in exclusive mode)</returns>
        private static bool TryOpenAndAddDevice(HidDevice hDevice, ScanReport report)
        {
            VidPidInfo metainfo = knownDevices.Single(x => x.vid == hDevice.Attributes.VendorId &&
                x.pid == hDevice.Attributes.ProductId);

            if (!metainfo.featureSet.HasFlag(VidPidFeatureSet.VendorDefinedDevice) &&
                hDevice.Capabilities.UsagePage >= 0xFF00)
            {
                // Ignore devices using Vendor-Defined HID Usage Pages (expected to ignore the Nacon Revolution Pro programming interface)
                report.IgnoredPaths.Add(hDevice.DevicePath);
                return false;
            }
            else if (DevicePaths.Contains(hDevice.DevicePath))
                return true; // BT/USB endpoint already open once

            if (!hDevice.IsOpen)
            {
                hDevice.OpenDevice(isExclusiveMode);
                if (!hDevice.IsOpen && isExclusiveMode)
                {
                    try
                    {
                        // Check if running with elevated permissions
                        WindowsIdentity identity = WindowsIdentity.GetCurrent();
                        WindowsPrincipal principal = new WindowsPrincipal(identity);
                        bool elevated = principal.IsInRole(WindowsBuiltInRole.Administrator);

                        if (!elevated)
                        {
                            // Tell the client to launch routine to re-enable a device
                            RequestElevationArgs eleArgs =
                                new RequestElevationArgs(Global.GetInstanceIdFromDevicePath(hDevice.DevicePath));
                            RequestElevation?.Invoke(eleArgs);
                            if (eleArgs.StatusCode == RequestElevationArgs.STATUS_SUCCESS)
                            {
                                hDevice.OpenDevice(isExclusiveMode);
                            }
                        }
                        else
                        {
                            reEnableDevice(Global.GetInstanceIdFromDevicePath(hDevice.DevicePath));
                            hDevice.OpenDevice(isExclusiveMode);
                        }
                    }
                    catch (Exception) { }
                }
                
                // TODO in exclusive mode, try to hold both open when both are connected
                if (isExclusiveMode && !hDevice.IsOpen)
                    hDevice.OpenDevice(false);

                if (!hDevice.IsOpen)
                {
                    report.OpenFailures.Add(new OpenFailure
                    {
                        Path = hDevice.DevicePath,
                        Name = metainfo.name,
                        Error = hDevice.LastOpenError,
                    });
                }
            }

            if (hDevice.IsOpen && metainfo.inputDevType == InputDeviceType.GameCube &&
                !GameCubeAdapterDevice.PortHasController(hDevice))
            {
                // Nothing plugged in this port of the adapter. Watched by CheckEmptyGameCubePorts
                report.EmptyGameCubePorts.Add(hDevice.DevicePath);
                report.IgnoredPaths.Add(hDevice.DevicePath);
                return false;
            }

            if (hDevice.IsOpen)
            {
                //string serial = hDevice.ReadSerial();
                string serial = DS4Device.BLANK_SERIAL;
                if (metainfo.inputDevType == InputDeviceType.DualSense)
                {
                    serial = hDevice.ReadSerial(DualSenseDevice.SERIAL_FEATURE_ID);
                }
                else if (metainfo.inputDevType == InputDeviceType.DS4 &&
                    metainfo.checkConnection(hDevice) == ConnectionType.SONYWA ||
                    metainfo.inputDevType == InputDeviceType.DS3 ||
                    metainfo.inputDevType == InputDeviceType.GameCube)
                {
                    serial = hDevice.GenerateFakeHwSerial();
                }
                else if (metainfo.inputDevType == InputDeviceType.JoyConGrip)
                {
                    // Blank serial will mean that a JoyCon is not docked to a side
                    serial = JoyConDevice.ReadUSBSerial(hDevice);
                }
                else
                {
                    serial = hDevice.ReadSerial(DS4Device.SERIAL_FEATURE_ID);
                }

                bool validSerial = !serial.Equals(DS4Device.BLANK_SERIAL);
                bool newdev = true;
                if (validSerial && deviceSerials.Contains(serial))
                {
                    // Check if Quick Charge flag is engaged
                    if (serialDevices.TryGetValue(serial, out DS4Device tempDev) && tempDev.ReadyQuickChargeDisconnect)
                    {
                        // Need to disconnect callback here to avoid deadlock
                        tempDev.Removal -= On_Removal;
                        // Call inner removal process here instead
                        InnerRemoveDevice(tempDev);
                        // Disconnect wireless device
                        tempDev.DisconnectWireless();
                    }
                    // happens when the BT endpoint already is open and the USB is plugged into the same host
                    else if (isExclusiveMode && hDevice.IsExclusive &&
                        !DisabledDevices.Contains(hDevice))
                    {
                        // Grab reference to exclusively opened HidDevice so device
                        // stays hidden to other processes
                        DisabledDevices.Add(hDevice);
                        //DevicePaths.Add(hDevice.DevicePath);
                        newdev = false;
                    }
                    else
                    {
                        // Using shared mode. Serial already exists. Ignore device
                        newdev = false;
                        report.SkippedDuplicate++;
                        report.IgnoredPaths.Add(hDevice.DevicePath);
                    }
                }

                if (newdev && validSerial)
                {
                    DS4Device ds4Device = InputDeviceFactory.CreateDevice(metainfo.inputDevType, hDevice, metainfo.name, metainfo.featureSet);
                    //DS4Device ds4Device = new DS4Device(hDevice, metainfo.name, metainfo.featureSet);
                    if (ds4Device == null)
                    {
                        // No compatible device type was found. Skip
                        report.IgnoredPaths.Add(hDevice.DevicePath);
                        return false;
                    }

                    PrepareDS4Init?.Invoke(ds4Device);
                    ds4Device.PostInit();
                    //Thread.Sleep(100);
                    PostDS4Init?.Invoke(ds4Device);
                    //ds4Device.Removal += On_Removal;
                    if (!ds4Device.ExitOutputThread)
                    {
                        Devices.Add(hDevice.DevicePath, ds4Device);
                        DevicePaths.Add(hDevice.DevicePath);
                        deviceSerials.Add(serial);
                        serialDevices.Add(serial, ds4Device);
                        AppLogger.LogToGui($"{DS4WinWPF.Properties.Resources.FoundController} {ds4Device.getMacAddress()} ({ds4Device.getConnectionType()}) ({ds4Device.DisplayName}).",false);
                        report.Added++;
                        report.AddedNames.Add($"{ds4Device.DisplayName} ({ds4Device.getConnectionType()})");
                        return true;
                    }
                    else
                    {
                        // Initialization failed. Make sure no worker thread is left behind
                        ds4Device.StopUpdate();
                        report.Errors++;
                    }
                }
            }

            return DisabledDevices.Contains(hDevice);
        }
        
        // Returns DS4 controllers that were found and are running
        public static IEnumerable<DS4Device> getDS4Controllers()
        {
            lock (Devices)
            {
                DS4Device[] controllers = new DS4Device[Devices.Count];
                Devices.Values.CopyTo(controllers, 0);
                return controllers;
            }
        }

        public static void stopControllers()
        {
            lock (Devices)
            {
                IEnumerable<DS4Device> devices = Devices.Values.ToArray();
                //foreach (DS4Device device in devices)
                //for (int i = 0, devCount = devices.Count(); i < devCount; i++)
                for (var devEnum = devices.GetEnumerator(); devEnum.MoveNext();)
                {
                    DS4Device device = devEnum.Current;
                    //DS4Device device = devices.ElementAt(i);
                    device.StopUpdate();
                    //device.runRemoval();
                    device.HidDevice.CloseDevice();
                }

                foreach (HidDevice disabledDev in DisabledDevices)
                {
                    try
                    {
                        disabledDev.CloseDevice();
                    }
                    catch { }
                }

                Devices.Clear();
                DevicePaths.Clear();
                deviceSerials.Clear();
                DisabledDevices.Clear();
                serialDevices.Clear();
                ignoredPaths = new HashSet<string>();
                emptyGameCubePorts = new HashSet<string>();
                lastScanSummary = null;
            }
        }

        // Called when devices is disconnected, timed out or has input reading failure
        public static void On_Removal(object sender, EventArgs e)
        {
            DS4Device device = (DS4Device)sender;
            RemoveDevice(device);
        }

        public static void RemoveDevice(DS4Device device)
        {
            lock (Devices)
            {
                InnerRemoveDevice(device);
            }
        }

        private static void InnerRemoveDevice(DS4Device device)
        {
            if (device != null)
            {
                device.HidDevice.CloseDevice();
                Devices.Remove(device.HidDevice.DevicePath);
                DevicePaths.Remove(device.HidDevice.DevicePath);
                deviceSerials.Remove(device.MacAddress);
                serialDevices.Remove(device.MacAddress);
                //purgeHiddenExclusiveDevices();

                if (device is GameCubeAdapterDevice gcDevice && gcDevice.PortEmptied)
                {
                    // The adapter is still there. Watch the port until a controller
                    // is plugged in again instead of rescanning every device
                    ignoredPaths.Add(device.HidDevice.DevicePath);
                    emptyGameCubePorts.Add(device.HidDevice.DevicePath);
                }
            }
        }

        /// <summary>
        /// Look for a controller plugged in a port of a GameCube adapter that was empty
        /// at the last scan. Cheap when there is no adapter
        /// </summary>
        /// <returns>True when a scan should run to add the controller</returns>
        public static bool CheckEmptyGameCubePorts()
        {
            List<string> ports;
            lock (Devices)
            {
                if (emptyGameCubePorts.Count == 0)
                {
                    return false;
                }

                ports = emptyGameCubePorts.ToList();
            }

            bool found = false;
            foreach (string path in ports)
            {
                bool gone = false;
                try
                {
                    using HidDevice port = new HidDevice(path);
                    if (port.EnumerationOpenFailed)
                    {
                        gone = true;
                    }
                    else
                    {
                        // Shared: never take the port away from a game while probing
                        port.OpenDevice(false);
                        if (!port.IsOpen)
                        {
                            gone = true;
                        }
                        else if (GameCubeAdapterDevice.PortHasController(port))
                        {
                            found = true;
                        }
                    }
                }
                catch (Exception)
                {
                    gone = true;
                }

                if (gone)
                {
                    // Adapter unplugged. A device change scan follows anyway
                    lock (Devices)
                    {
                        emptyGameCubePorts.Remove(path);
                    }
                }
            }

            return found;
        }

        public static void UpdateSerial(object sender, EventArgs e)
        {
            lock (Devices)
            {
                DS4Device device = (DS4Device)sender;
                if (device != null)
                {
                    string devPath = device.HidDevice.DevicePath;
                    string serial = device.getMacAddress();
                    if (Devices.ContainsKey(devPath))
                    {
                        deviceSerials.Remove(serial);
                        serialDevices.Remove(serial);
                        device.updateSerial();
                        serial = device.getMacAddress();
                        if (DS4Device.isValidSerial(serial))
                        {
                            deviceSerials.Add(serial);
                            serialDevices.Add(serial, device);
                        }

                        if (device.ShouldRunCalib())
                            device.RefreshCalibration();
                    }
                }
            }
        }

        private static void purgeHiddenExclusiveDevices()
        {
            int disabledDevCount = DisabledDevices.Count;
            if (disabledDevCount > 0)
            {
                List<HidDevice> disabledDevList = new List<HidDevice>();
                for (var devEnum = DisabledDevices.GetEnumerator(); devEnum.MoveNext();)
                //for (int i = 0, arlen = disabledDevCount; i < arlen; i++)
                {
                    //HidDevice tempDev = DisabledDevices.ElementAt(i);
                    HidDevice tempDev = devEnum.Current;
                    if (tempDev != null)
                    {
                        if (tempDev.IsOpen && tempDev.IsConnected)
                        {
                            disabledDevList.Add(tempDev);
                        }
                        else if (tempDev.IsOpen)
                        {
                            if (!tempDev.IsConnected)
                            {
                                try
                                {
                                    tempDev.CloseDevice();
                                }
                                catch { }
                            }

                            if (DevicePaths.Contains(tempDev.DevicePath))
                            {
                                DevicePaths.Remove(tempDev.DevicePath);
                            }
                        }
                    }
                }

                DisabledDevices.Clear();
                DisabledDevices.AddRange(disabledDevList);
            }
        }

        /// <summary>
        /// Look for supported controllers that Windows knows about but that cannot
        /// be used, and fix what can be fixed. Such a device may not expose any HID
        /// interface, so the normal scan cannot see it and would never reconnect it,
        /// even after restarting DS4Windows:
        /// - a device disabled in Windows is enabled again
        /// - a device that failed to start is restarted
        /// - other Device Manager problems, and a Bluetooth controller that is
        ///   connected without any HID device, are written to the log once
        /// Safe to call often. Does nothing if another check is already running
        /// </summary>
        public static void RunHealthCheck()
        {
            if (!Monitor.TryEnter(healthLock))
            {
                return;
            }

            try
            {
                ControllerHealthScan scan;
                try
                {
                    scan = ControllerHealth.Scan(IsKnownVidPid);
                }
                catch (Exception ex)
                {
                    if (reportedNodeIssues.Add("scan-error:" + ex.Message))
                    {
                        AppLogger.LogToGui($"Failed to inspect controller devices: {ex.Message}", true);
                    }

                    return;
                }

                DateTime now = DateTime.UtcNow;
                CheckProblemNodes(scan, now);
                CheckBluetoothWithoutHid(scan, now);
            }
            finally
            {
                Monitor.Exit(healthLock);
            }
        }

        private static void CheckProblemNodes(ControllerHealthScan scan, DateTime now)
        {
            HashSet<string> currentKeys = new HashSet<string>();
            foreach (ControllerNodeIssue issue in scan.ProblemNodes)
            {
                string key = $"{issue.InstanceId}#{issue.Problem}";
                currentKeys.Add(key);
                if (reportedNodeIssues.Add(key))
                {
                    AppLogger.LogToGui($"Controller device {issue.InstanceId}: " +
                        ConnectionHelpers.DescribeProblem(issue.Problem), true);
                }

                // Only HID nodes are handled by the elevated helper
                if (!ConnectionHelpers.IsRecoverableProblem(issue.Problem) ||
                    !issue.InstanceId.StartsWith(@"HID\", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (nodeRecoveryAttempts.TryGetValue(key, out DateTime lastAttempt) &&
                    (now - lastAttempt).TotalSeconds < NODE_RECOVERY_COOLDOWN_SECONDS)
                {
                    continue;
                }

                nodeRecoveryAttempts[key] = now;
                RecoverNode(issue);
            }

            reportedNodeIssues.RemoveWhere(k => !k.StartsWith("scan-error:") && !currentKeys.Contains(k));
            foreach (string staleKey in nodeRecoveryAttempts.Keys.ToList())
            {
                if (!currentKeys.Contains(staleKey) &&
                    (now - nodeRecoveryAttempts[staleKey]).TotalSeconds >= NODE_RECOVERY_COOLDOWN_SECONDS)
                {
                    nodeRecoveryAttempts.Remove(staleKey);
                }
            }
        }

        private static void RecoverNode(ControllerNodeIssue issue)
        {
            bool enableOnly = issue.Problem == NativeMethods.CM_PROB_DISABLED;
            AppLogger.LogToGui(enableOnly ?
                $"Enabling controller device {issue.InstanceId} again" :
                $"Restarting controller device {issue.InstanceId}", true);

            try
            {
                bool done;
                if (Global.IsAdministrator())
                {
                    if (enableOnly)
                        enableDevice(issue.InstanceId);
                    else
                        restartDevice(issue.InstanceId);

                    done = true;
                }
                else
                {
                    RequestElevationArgs eleArgs = new RequestElevationArgs(issue.InstanceId)
                    {
                        Operation = enableOnly ? ElevatedOperation.Enable : ElevatedOperation.Restart,
                    };
                    RequestElevation?.Invoke(eleArgs);
                    done = eleArgs.StatusCode == RequestElevationArgs.STATUS_SUCCESS;
                }

                if (!done)
                {
                    AppLogger.LogToGui($"Could not fix controller device {issue.InstanceId}", true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogToGui($"Could not fix controller device {issue.InstanceId}: {ex.Message}", true);
            }
        }

        private static void CheckBluetoothWithoutHid(ControllerHealthScan scan, DateTime now)
        {
            HashSet<string> currentMacs = new HashSet<string>();
            foreach (BluetoothHidCandidate candidate in scan.BluetoothWithoutHid)
            {
                currentMacs.Add(candidate.Mac);
                if (!ConnectionHelpers.IsBluetoothDeviceConnected(candidate.Mac))
                {
                    // Paired but switched off, which is normal
                    bluetoothWithoutHidSince.Remove(candidate.Mac);
                    reportedBluetoothIssues.Remove(candidate.Mac);
                    continue;
                }

                // Windows creates the HID device a moment after the connection.
                // Only report a controller that stays without one
                if (!bluetoothWithoutHidSince.TryGetValue(candidate.Mac, out DateTime since))
                {
                    bluetoothWithoutHidSince[candidate.Mac] = now;
                    continue;
                }

                if ((now - since).TotalSeconds >= BLUETOOTH_WITHOUT_HID_GRACE_SECONDS &&
                    reportedBluetoothIssues.Add(candidate.Mac))
                {
                    AppLogger.LogToGui($"Controller {candidate.Mac} is connected over Bluetooth but Windows did not " +
                        "create its HID device. Turn the controller off and on again. If that does not help, " +
                        "remove it from the Bluetooth devices in Windows and pair it again", true);
                }
            }

            foreach (string mac in bluetoothWithoutHidSince.Keys.ToList())
            {
                if (!currentMacs.Contains(mac))
                {
                    bluetoothWithoutHidSince.Remove(mac);
                    reportedBluetoothIssues.Remove(mac);
                }
            }
        }

        /// <summary>
        /// Open a device node by instance id. Works whatever the state of the
        /// node, unlike a lookup by device interface that needs the node to run
        /// </summary>
        private static IntPtr OpenDeviceNode(string deviceInstanceId, out NativeMethods.SP_DEVINFO_DATA deviceInfoData)
        {
            deviceInfoData = new NativeMethods.SP_DEVINFO_DATA();
            deviceInfoData.cbSize = Marshal.SizeOf(deviceInfoData);
            IntPtr deviceInfoSet = NativeMethods.SetupDiCreateDeviceInfoList(IntPtr.Zero, 0);
            if (deviceInfoSet.ToInt64() == NativeMethods.INVALID_HANDLE_VALUE)
            {
                throw new Exception("Error creating device info set, error code = " + Marshal.GetLastWin32Error());
            }

            if (!NativeMethods.SetupDiOpenDeviceInfo(deviceInfoSet, deviceInstanceId, IntPtr.Zero, 0, ref deviceInfoData))
            {
                int error = Marshal.GetLastWin32Error();
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
                throw new Exception("Error getting device info data, error code = " + error);
            }

            return deviceInfoSet;
        }

        /// <summary>
        /// Enable a device that is currently disabled. Needs administrator rights
        /// </summary>
        public static void enableDevice(string deviceInstanceId)
        {
            IntPtr deviceInfoSet = OpenDeviceNode(deviceInstanceId, out NativeMethods.SP_DEVINFO_DATA deviceInfoData);
            try
            {
                EnableDeviceWithRetry(deviceInfoSet, ref deviceInfoData);
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }

        /// <summary>
        /// Disable then enable a device node, whatever its current state.
        /// Needs administrator rights
        /// </summary>
        public static void restartDevice(string deviceInstanceId)
        {
            IntPtr deviceInfoSet = OpenDeviceNode(deviceInstanceId, out NativeMethods.SP_DEVINFO_DATA deviceInfoData);
            try
            {
                // A node that is stopped may refuse to be disabled. Enable it anyway
                ChangeDeviceState(deviceInfoSet, ref deviceInfoData, NativeMethods.DICS_DISABLE);
                Thread.Sleep(500);
                EnableDeviceWithRetry(deviceInfoSet, ref deviceInfoData);
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }

        private static int ChangeDeviceState(IntPtr deviceInfoSet,
            ref NativeMethods.SP_DEVINFO_DATA deviceInfoData, int stateChange)
        {
            NativeMethods.SP_PROPCHANGE_PARAMS propChangeParams = new NativeMethods.SP_PROPCHANGE_PARAMS();
            propChangeParams.classInstallHeader.cbSize = Marshal.SizeOf(propChangeParams.classInstallHeader);
            propChangeParams.classInstallHeader.installFunction = NativeMethods.DIF_PROPERTYCHANGE;
            propChangeParams.stateChange = stateChange;
            propChangeParams.scope = NativeMethods.DICS_FLAG_GLOBAL;
            propChangeParams.hwProfile = 0;
            if (!NativeMethods.SetupDiSetClassInstallParams(deviceInfoSet, ref deviceInfoData,
                ref propChangeParams, Marshal.SizeOf(propChangeParams)))
            {
                return Marshal.GetLastWin32Error();
            }

            if (!NativeMethods.SetupDiCallClassInstaller(NativeMethods.DIF_PROPERTYCHANGE, deviceInfoSet, ref deviceInfoData))
            {
                return Marshal.GetLastWin32Error();
            }

            return 0;
        }

        private static void EnableDeviceWithRetry(IntPtr deviceInfoSet,
            ref NativeMethods.SP_DEVINFO_DATA deviceInfoData)
        {
            int error = 0;
            for (int attempt = 0; attempt < ENABLE_ATTEMPTS; attempt++)
            {
                error = ChangeDeviceState(deviceInfoSet, ref deviceInfoData, NativeMethods.DICS_ENABLE);
                if (error == 0)
                {
                    return;
                }

                System.Threading.Thread.Sleep(300);
            }

            throw new Exception("Error enabling device, error code = " + error);
        }

        public static void reEnableDevice(string deviceInstanceId)
        {
            bool success;
            Guid hidGuid = new Guid();
            NativeMethods.HidD_GetHidGuid(ref hidGuid);
            IntPtr deviceInfoSet = NativeMethods.SetupDiGetClassDevs(ref hidGuid, deviceInstanceId, 0, NativeMethods.DIGCF_PRESENT | NativeMethods.DIGCF_DEVICEINTERFACE);
            if (deviceInfoSet.ToInt64() == NativeMethods.INVALID_HANDLE_VALUE)
            {
                throw new Exception("Error getting device info set, error code = " + Marshal.GetLastWin32Error());
            }

            try
            {
                NativeMethods.SP_DEVINFO_DATA deviceInfoData = new NativeMethods.SP_DEVINFO_DATA();
                deviceInfoData.cbSize = Marshal.SizeOf(deviceInfoData);
                success = NativeMethods.SetupDiEnumDeviceInfo(deviceInfoSet, 0, ref deviceInfoData);
                if (!success)
                {
                    throw new Exception("Error getting device info data, error code = " + Marshal.GetLastWin32Error());
                }
                success = NativeMethods.SetupDiEnumDeviceInfo(deviceInfoSet, 1, ref deviceInfoData); // Checks that we have a unique device
                if (success)
                {
                    throw new Exception("Can't find unique device");
                }

                NativeMethods.SP_PROPCHANGE_PARAMS propChangeParams = new NativeMethods.SP_PROPCHANGE_PARAMS();
                propChangeParams.classInstallHeader.cbSize = Marshal.SizeOf(propChangeParams.classInstallHeader);
                propChangeParams.classInstallHeader.installFunction = NativeMethods.DIF_PROPERTYCHANGE;
                propChangeParams.stateChange = NativeMethods.DICS_DISABLE;
                propChangeParams.scope = NativeMethods.DICS_FLAG_GLOBAL;
                propChangeParams.hwProfile = 0;
                success = NativeMethods.SetupDiSetClassInstallParams(deviceInfoSet, ref deviceInfoData, ref propChangeParams, Marshal.SizeOf(propChangeParams));
                if (!success)
                {
                    throw new Exception("Error setting class install params, error code = " + Marshal.GetLastWin32Error());
                }
                success = NativeMethods.SetupDiCallClassInstaller(NativeMethods.DIF_PROPERTYCHANGE, deviceInfoSet, ref deviceInfoData);
                // TEST: If previous SetupDiCallClassInstaller fails, just continue
                // otherwise device will likely get permanently disabled.
                /*if (!success)
                {
                    throw new Exception("Error disabling device, error code = " + Marshal.GetLastWin32Error());
                }
                */

                //System.Threading.Thread.Sleep(50);
                sw.Restart();
                while (sw.ElapsedMilliseconds < 500)
                {
                    // Use SpinWait to keep control of current thread. Using Sleep could potentially
                    // cause other events to get run out of order
                    System.Threading.Thread.SpinWait(250);
                }
                sw.Stop();

                // Never leave the device disabled because of a transient failure
                EnableDeviceWithRetry(deviceInfoSet, ref deviceInfoData);

                //System.Threading.Thread.Sleep(50);
                /*sw.Restart();
                while (sw.ElapsedMilliseconds < 50)
                {
                    // Use SpinWait to keep control of current thread. Using Sleep could potentially
                    // cause other events to get run out of order
                    System.Threading.Thread.SpinWait(100);
                }
                sw.Stop();
                */
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }
        }
    }
}
