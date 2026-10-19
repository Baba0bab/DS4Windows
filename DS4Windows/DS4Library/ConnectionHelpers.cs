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
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace DS4Windows
{
    /// <summary>
    /// Pure helpers used by the connection code. Public and static so that
    /// they can be unit tested
    /// </summary>
    public static class ConnectionHelpers
    {
        // Id source prefix of the 32-bit vendor field in Bluetooth ids (VID&0002054C).
        // 0002 means the vendor id was assigned by the USB-IF
        private const int USB_IF_VENDOR_SOURCE = 2;
        private const int MAX_RESCAN_DELAY_SECONDS = 120;
        private const int BASE_RESCAN_DELAY_SECONDS = 5;

        private static readonly Regex vidPidRegex =
            new Regex(@"VID[_&]([0-9A-F]{4,8})[_&]PID[_&]([0-9A-F]{4})",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex bluetoothMacRegex =
            new Regex(@"&([0-9A-F]{12})_C[0-9A-F]+$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>
        /// Read the USB vendor and product ids from a device instance id or a
        /// HID device path. Handles the USB form (VID_054C&amp;PID_09CC) and the
        /// Bluetooth form (VID&amp;0002054C_PID&amp;09CC)
        /// </summary>
        public static bool TryParseVidPid(string text, out int vid, out int pid)
        {
            vid = 0;
            pid = 0;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            Match match = vidPidRegex.Match(text);
            if (!match.Success)
            {
                return false;
            }

            string vidText = match.Groups[1].Value;
            if (vidText.Length > 4)
            {
                int source = Convert.ToInt32(vidText.Substring(0, vidText.Length - 4), 16);
                if (source != USB_IF_VENDOR_SOURCE)
                {
                    // Vendor id assigned by the Bluetooth SIG. Not comparable with a USB vendor id
                    return false;
                }

                vidText = vidText.Substring(vidText.Length - 4);
            }

            vid = Convert.ToInt32(vidText, 16);
            pid = Convert.ToInt32(match.Groups[2].Value, 16);
            return true;
        }

        /// <summary>
        /// Read the Bluetooth address (AA:BB:CC:DD:EE:FF) from the instance id
        /// of a BTHENUM service node
        /// </summary>
        public static bool TryParseBluetoothMac(string instanceId, out string mac)
        {
            mac = null;
            if (string.IsNullOrEmpty(instanceId))
            {
                return false;
            }

            Match match = bluetoothMacRegex.Match(instanceId);
            if (!match.Success)
            {
                return false;
            }

            string hex = match.Groups[1].Value.ToUpperInvariant();
            mac = $"{hex.Substring(0, 2)}:{hex.Substring(2, 2)}:{hex.Substring(4, 2)}:" +
                $"{hex.Substring(6, 2)}:{hex.Substring(8, 2)}:{hex.Substring(10, 2)}";
            return true;
        }

        /// <summary>
        /// Delay before the next automatic rescan when a controller is visible
        /// to Windows but the previous scans could not use it. Grows from 5
        /// seconds up to 2 minutes
        /// </summary>
        /// <param name="futileScans">Consecutive scans that left the situation unchanged</param>
        public static TimeSpan NextRescanDelay(int futileScans)
        {
            int step = Math.Clamp(futileScans, 0, 10);
            int seconds = Math.Min(BASE_RESCAN_DELAY_SECONDS << step, MAX_RESCAN_DELAY_SECONDS);
            return TimeSpan.FromSeconds(seconds);
        }

        /// <summary>
        /// Plain language text for a Device Manager problem code (CM_PROB_*)
        /// </summary>
        public static string DescribeProblem(uint problem)
        {
            switch (problem)
            {
                case 10: return "Windows could not start the device (Device Manager code 10)";
                case 14: return "the device needs a Windows restart (Device Manager code 14)";
                case 22: return "the device is disabled in Windows (Device Manager code 22)";
                case 28: return "no driver is installed for the device (Device Manager code 28)";
                case 31: return "Windows could not load the driver (Device Manager code 31)";
                case 37: return "the driver could not initialize (Device Manager code 37)";
                case 38: return "a previous instance of the driver is still in memory (Device Manager code 38)";
                case 39: return "the driver is corrupted or missing (Device Manager code 39)";
                case 43: return "the device reported a problem and Windows stopped it (Device Manager code 43)";
                case 48: return "the driver is blocked by Windows (Device Manager code 48)";
                case 52: return "the driver is not signed (Device Manager code 52)";
                default: return $"Windows reports a problem with the device (Device Manager code {problem})";
            }
        }

        /// <summary>
        /// Explain a Win32 error returned when opening a HID interface
        /// </summary>
        public static string DescribeOpenError(int error)
        {
            switch (error)
            {
                case 0: return "unknown error";
                case 2:
                case 3: return "error 2: interface not found, hidden or being removed";
                case 5: return "error 5: access denied";
                case 32: return "error 32: used by another application";
                default: return $"error {error}";
            }
        }

        /// <summary>
        /// True when restarting or enabling the device node can plausibly fix
        /// the problem
        /// </summary>
        public static bool IsRecoverableProblem(uint problem)
        {
            return problem == NativeMethods.CM_PROB_DISABLED ||
                problem == NativeMethods.CM_PROB_FAILED_START;
        }

        /// <summary>
        /// Ask Windows if a paired Bluetooth device is currently connected
        /// </summary>
        public static bool IsBluetoothDeviceConnected(string mac)
        {
            if (string.IsNullOrEmpty(mac))
            {
                return false;
            }

            ulong address;
            try
            {
                address = Convert.ToUInt64(mac.Replace(":", string.Empty), 16);
            }
            catch (FormatException)
            {
                return false;
            }

            NativeMethods.BLUETOOTH_FIND_RADIO_PARAMS findParams = new NativeMethods.BLUETOOTH_FIND_RADIO_PARAMS();
            findParams.dwSize = Marshal.SizeOf(findParams);
            IntPtr radio = IntPtr.Zero;
            IntPtr find = NativeMethods.BluetoothFindFirstRadio(ref findParams, ref radio);
            if (find == IntPtr.Zero)
            {
                return false;
            }

            bool connected = false;
            try
            {
                while (!connected && radio != IntPtr.Zero)
                {
                    NativeMethods.BLUETOOTH_DEVICE_INFO info = new NativeMethods.BLUETOOTH_DEVICE_INFO();
                    info.dwSize = Marshal.SizeOf(info);
                    info.Address = address;
                    uint result = NativeMethods.BluetoothGetDeviceInfo(radio, ref info);
                    NativeMethods.CloseHandle(radio);
                    radio = IntPtr.Zero;

                    connected = result == 0 && info.fConnected;
                    if (!connected && !NativeMethods.BluetoothFindNextRadio(find, ref radio))
                    {
                        radio = IntPtr.Zero;
                    }
                }
            }
            finally
            {
                if (radio != IntPtr.Zero)
                {
                    NativeMethods.CloseHandle(radio);
                }

                NativeMethods.BluetoothFindRadioClose(find);
            }

            return connected;
        }
    }
}
