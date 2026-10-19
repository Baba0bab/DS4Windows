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

        private static readonly Regex vidPidRegex =
            new Regex(@"VID[_&]([0-9A-F]{4,8})[_&]PID[_&]([0-9A-F]{4})",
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

    }
}
