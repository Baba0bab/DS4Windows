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
using System.Runtime.InteropServices;

namespace DS4Windows
{
    /// <summary>
    /// A supported controller node reported by Windows with a problem code
    /// </summary>
    internal sealed class ControllerNodeIssue
    {
        public string InstanceId;
        public uint Problem;
    }

    /// <summary>
    /// Bluetooth HID service of a paired controller that has no HID device below it
    /// </summary>
    internal sealed class BluetoothHidCandidate
    {
        public string InstanceId;
        public string Mac;
    }

    internal sealed class ControllerHealthScan
    {
        public readonly List<ControllerNodeIssue> ProblemNodes = new List<ControllerNodeIssue>();
        public readonly List<BluetoothHidCandidate> BluetoothWithoutHid = new List<BluetoothHidCandidate>();
    }

    /// <summary>
    /// Looks at the Windows device tree for supported controllers that exist
    /// but cannot be used, in cases where HID enumeration shows nothing
    /// </summary>
    internal static class ControllerHealth
    {
        private const uint DN_HAS_PROBLEM = 0x00000400;
        private const string BT_HID_SERVICE_PREFIX = @"BTHENUM\{00001124-";
        // HIDClass device setup class (not the HID device interface class)
        private static readonly Guid hidSetupClassGuid = new Guid("745a17a0-74d3-11d0-b6fe-00a0c90f57da");

        /// <param name="isKnownDevice">Tells if a vendor and product id belongs to a supported controller</param>
        public static ControllerHealthScan Scan(Func<int, int, bool> isKnownDevice)
        {
            ControllerHealthScan result = new ControllerHealthScan();
            Guid classGuid = hidSetupClassGuid;
            IntPtr deviceInfoSet = NativeMethods.SetupDiGetClassDevs(ref classGuid, null, 0, NativeMethods.DIGCF_PRESENT);
            if (deviceInfoSet.ToInt64() == NativeMethods.INVALID_HANDLE_VALUE)
            {
                return result;
            }

            try
            {
                NativeMethods.SP_DEVINFO_DATA deviceInfoData = new NativeMethods.SP_DEVINFO_DATA();
                deviceInfoData.cbSize = Marshal.SizeOf(deviceInfoData);
                char[] idBuffer = new char[512];
                for (int i = 0; NativeMethods.SetupDiEnumDeviceInfo(deviceInfoSet, i, ref deviceInfoData); i++)
                {
                    int requiredSize = 0;
                    if (!NativeMethods.SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfoData,
                        idBuffer, idBuffer.Length, ref requiredSize))
                    {
                        continue;
                    }

                    string instanceId = new string(idBuffer, 0, Math.Max(0, requiredSize - 1));
                    if (!ConnectionHelpers.TryParseVidPid(instanceId, out int vid, out int pid) ||
                        !isKnownDevice(vid, pid))
                    {
                        continue;
                    }

                    uint devInst = (uint)deviceInfoData.DevInst;
                    if (NativeMethods.CM_Get_DevNode_Status(out uint status, out uint problem, devInst, 0) !=
                        NativeMethods.CR_SUCCESS)
                    {
                        continue;
                    }

                    if ((status & DN_HAS_PROBLEM) != 0 && problem != 0)
                    {
                        result.ProblemNodes.Add(new ControllerNodeIssue { InstanceId = instanceId, Problem = problem });
                        continue;
                    }

                    if (instanceId.StartsWith(BT_HID_SERVICE_PREFIX, StringComparison.OrdinalIgnoreCase) &&
                        ConnectionHelpers.TryParseBluetoothMac(instanceId, out string mac) &&
                        NativeMethods.CM_Get_Child(out _, devInst, 0) != NativeMethods.CR_SUCCESS)
                    {
                        result.BluetoothWithoutHid.Add(new BluetoothHidCandidate { InstanceId = instanceId, Mac = mac });
                    }
                }
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }

            return result;
        }
    }
}
