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
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Nefarius.ViGEm.Client;

namespace DS4Windows
{
    public enum DriverStatusLevel
    {
        /// <summary>Not checked yet</summary>
        Unknown,
        /// <summary>Driver not found on the system</summary>
        NotInstalled,
        /// <summary>Driver found but obsolete or not responding</summary>
        Broken,
        /// <summary>Driver works but a newer one is available, or setup needs attention</summary>
        Outdated,
        /// <summary>Driver is at the latest known version</summary>
        UpToDate,
    }

    public enum DriverStatusReason
    {
        None,
        NotInstalled,
        Obsolete,
        NotResponding,
        UpdateAvailable,
        DuplicateInstances,
        UpToDate,
    }

    public class DriverStatusInfo
    {
        public DriverStatusLevel Level { get; init; } = DriverStatusLevel.Unknown;
        public DriverStatusReason Reason { get; init; } = DriverStatusReason.None;
        /// <summary>Version of the driver currently loaded by Windows</summary>
        public string DriverVersion { get; init; } = string.Empty;
        /// <summary>Version of the installer package (Programs and Features)</summary>
        public string PackageVersion { get; init; } = string.Empty;
        public string LatestDriverVersion { get; init; } = string.Empty;
        public string LatestPackageVersion { get; init; } = string.Empty;
        /// <summary>Number of present driver instances (ViGEmBus only)</summary>
        public int InstanceCount { get; init; }
        /// <summary>Control device held by another program (HidHide only)</summary>
        public bool ControlDeviceBusy { get; init; }
    }

    /// <summary>
    /// Check the state of the ViGEmBus and HidHide drivers against the latest
    /// known releases. The driver version differs from the installer package
    /// version, so both are tracked.
    /// </summary>
    public static class DriverStatus
    {
        // Keep in sync with the installer links in DS4Forms\WelcomeDialog.xaml.cs.
        // Driver versions are the ones shipped inside those installers.
        public const string LATEST_VIGEMBUS_PACKAGE = "1.22.0";
        public const string LATEST_VIGEMBUS_DRIVER = "1.21.442.0";
        public const string LATEST_HIDHIDE_PACKAGE = "1.5.230";
        public const string LATEST_HIDHIDE_DRIVER = "1.4.181.0";

        // Uninstall entry names used by the Nefarius installers
        private const string VIGEMBUS_PACKAGE_NAME = "ViGEm Bus Driver";
        private const string HIDHIDE_PACKAGE_NAME = "HidHide";

        private const string HIDHIDE_CONTROL_DEVICE = "\\\\.\\HidHide";
        private const int ERROR_ACCESS_DENIED = 5;

        public static DriverStatusInfo CheckViGEmBus()
        {
            List<Version> versions = Global.GetPresentViGEmBusVersions();
            string packageVersion = Util.GetInstalledPackageVersion(VIGEMBUS_PACKAGE_NAME);
            if (versions.Count == 0)
            {
                return new DriverStatusInfo
                {
                    Level = DriverStatusLevel.NotInstalled,
                    Reason = DriverStatusReason.NotInstalled,
                    PackageVersion = packageVersion,
                    LatestDriverVersion = LATEST_VIGEMBUS_DRIVER,
                    LatestPackageVersion = LATEST_VIGEMBUS_PACKAGE,
                };
            }

            // DS4Windows connects to the most recent bus found
            Version driverVersion = versions.Max();
            DriverStatusLevel level;
            DriverStatusReason reason;
            if (driverVersion < new Version(Global.MIN_TOUCHPAD_PASSTHRU_VIGEMBUS_VERSION))
            {
                level = DriverStatusLevel.Broken;
                reason = DriverStatusReason.Obsolete;
            }
            else if (!CanConnectToViGEmBus())
            {
                level = DriverStatusLevel.Broken;
                reason = DriverStatusReason.NotResponding;
            }
            else if (driverVersion < new Version(LATEST_VIGEMBUS_DRIVER))
            {
                level = DriverStatusLevel.Outdated;
                reason = DriverStatusReason.UpdateAvailable;
            }
            else if (versions.Count > 1)
            {
                level = DriverStatusLevel.Outdated;
                reason = DriverStatusReason.DuplicateInstances;
            }
            else
            {
                level = DriverStatusLevel.UpToDate;
                reason = DriverStatusReason.UpToDate;
            }

            return new DriverStatusInfo
            {
                Level = level,
                Reason = reason,
                DriverVersion = driverVersion.ToString(),
                PackageVersion = packageVersion,
                LatestDriverVersion = LATEST_VIGEMBUS_DRIVER,
                LatestPackageVersion = LATEST_VIGEMBUS_PACKAGE,
                InstanceCount = versions.Count,
            };
        }

        public static DriverStatusInfo CheckHidHide()
        {
            string packageVersion = Util.GetInstalledPackageVersion(HIDHIDE_PACKAGE_NAME);
            string driverVersionStr = Global.GetHidHideVersion();
            if (!Global.IsHidHideInstalled())
            {
                return new DriverStatusInfo
                {
                    Level = DriverStatusLevel.NotInstalled,
                    Reason = DriverStatusReason.NotInstalled,
                    PackageVersion = packageVersion,
                    LatestDriverVersion = LATEST_HIDHIDE_DRIVER,
                    LatestPackageVersion = LATEST_HIDHIDE_PACKAGE,
                };
            }

            Version.TryParse(driverVersionStr, out Version driverVersion);
            bool controlBusy = false;
            DriverStatusLevel level;
            DriverStatusReason reason;

            ControlDeviceState controlState = ProbeHidHideControlDevice();
            if (controlState == ControlDeviceState.Failed)
            {
                level = DriverStatusLevel.Broken;
                reason = DriverStatusReason.NotResponding;
            }
            else
            {
                // The control device allows a single handle at a time. Access
                // denied means another program (HidHide client) holds it.
                controlBusy = controlState == ControlDeviceState.Busy;
                if (driverVersion != null && driverVersion < new Version(LATEST_HIDHIDE_DRIVER))
                {
                    level = DriverStatusLevel.Outdated;
                    reason = DriverStatusReason.UpdateAvailable;
                }
                else
                {
                    level = DriverStatusLevel.UpToDate;
                    reason = DriverStatusReason.UpToDate;
                }
            }

            return new DriverStatusInfo
            {
                Level = level,
                Reason = reason,
                DriverVersion = driverVersionStr ?? string.Empty,
                PackageVersion = packageVersion,
                LatestDriverVersion = LATEST_HIDHIDE_DRIVER,
                LatestPackageVersion = LATEST_HIDHIDE_PACKAGE,
                ControlDeviceBusy = controlBusy,
            };
        }

        private static bool CanConnectToViGEmBus()
        {
            try
            {
                using ViGEmClient client = new ViGEmClient();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private enum ControlDeviceState
        {
            Ok,
            Busy,
            Failed,
        }

        private static ControlDeviceState ProbeHidHideControlDevice()
        {
            using SafeFileHandle handle = NativeMethods.CreateFile(HIDHIDE_CONTROL_DEVICE,
                NativeMethods.GENERIC_READ,
                NativeMethods.FILE_SHARE_READ | NativeMethods.FILE_SHARE_WRITE,
                IntPtr.Zero,
                NativeMethods.OpenExisting,
                NativeMethods.FILE_ATTRIBUTE_NORMAL, 0);
            if (!handle.IsInvalid)
            {
                return ControlDeviceState.Ok;
            }

            return Marshal.GetLastWin32Error() == ERROR_ACCESS_DENIED ?
                ControlDeviceState.Busy : ControlDeviceState.Failed;
        }
    }
}
