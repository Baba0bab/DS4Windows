/*
DS4Windows
Copyright (C) 2026  Baba0bab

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

namespace DS4Windows
{
    /// <summary>
    /// Reads XInput controllers the way games do, through xinput1_4.dll
    /// (shipped with Windows 8 and later). Used by the XInput Tester window.
    /// </summary>
    public static class XInputMethods
    {
        public const int SLOT_COUNT = 4;

        public const uint ERROR_SUCCESS = 0;
        public const uint ERROR_DEVICE_NOT_CONNECTED = 0x48F;

        [Flags]
        public enum Buttons : ushort
        {
            None = 0,
            DPadUp = 0x0001,
            DPadDown = 0x0002,
            DPadLeft = 0x0004,
            DPadRight = 0x0008,
            Start = 0x0010,
            Back = 0x0020,
            LeftThumb = 0x0040,
            RightThumb = 0x0080,
            LeftShoulder = 0x0100,
            RightShoulder = 0x0200,
            // Only reported by the undocumented XInputGetStateEx
            Guide = 0x0400,
            A = 0x1000,
            B = 0x2000,
            X = 0x4000,
            Y = 0x8000,
        }

        public enum DeviceSubType : byte
        {
            Unknown = 0x00,
            Gamepad = 0x01,
            Wheel = 0x02,
            ArcadeStick = 0x03,
            FlightStick = 0x04,
            DancePad = 0x05,
            Guitar = 0x06,
            GuitarAlternate = 0x07,
            DrumKit = 0x08,
            GuitarBass = 0x0B,
            ArcadePad = 0x13,
        }

        [Flags]
        public enum CapabilityFlags : ushort
        {
            None = 0,
            ForceFeedback = 0x0001,
            Wireless = 0x0002,
            Voice = 0x0004,
            PluginModules = 0x0008,
            NoNavigation = 0x0010,
        }

        public enum BatteryType : byte
        {
            Disconnected = 0x00,
            Wired = 0x01,
            Alkaline = 0x02,
            NiMH = 0x03,
            Unknown = 0xFF,
        }

        public enum BatteryLevel : byte
        {
            Empty = 0x00,
            Low = 0x01,
            Medium = 0x02,
            Full = 0x03,
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Gamepad
        {
            public Buttons Buttons;
            public byte LeftTrigger;
            public byte RightTrigger;
            public short ThumbLX;
            public short ThumbLY;
            public short ThumbRX;
            public short ThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct State
        {
            public uint PacketNumber;
            public Gamepad Gamepad;
            // XInputGetStateEx writes 4 more bytes than XInputGetState
            private uint reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Vibration
        {
            public ushort LeftMotorSpeed;
            public ushort RightMotorSpeed;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Capabilities
        {
            public byte Type;
            public DeviceSubType SubType;
            public CapabilityFlags Flags;
            public Gamepad Gamepad;
            public Vibration Vibration;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BatteryInformation
        {
            public BatteryType BatteryType;
            public BatteryLevel BatteryLevel;
        }

        private const string DLL = "xinput1_4.dll";
        private const byte BATTERY_DEVTYPE_GAMEPAD = 0x00;

        [DllImport(DLL, EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState(uint userIndex, out State state);

        // Undocumented export (ordinal 100) that also reports the Guide button.
        [DllImport(DLL, EntryPoint = "#100")]
        private static extern uint XInputGetStateEx(uint userIndex, out State state);

        [DllImport(DLL, EntryPoint = "XInputSetState")]
        private static extern uint XInputSetState(uint userIndex, ref Vibration vibration);

        [DllImport(DLL, EntryPoint = "XInputGetCapabilities")]
        private static extern uint XInputGetCapabilities(uint userIndex, uint flags, out Capabilities capabilities);

        [DllImport(DLL, EntryPoint = "XInputGetBatteryInformation")]
        private static extern uint XInputGetBatteryInformation(uint userIndex, byte devType, out BatteryInformation information);

        private static bool getStateExAvailable = true;

        /// <summary>False when xinput1_4.dll cannot be loaded at all.</summary>
        public static bool Available { get; private set; } = true;

        /// <summary>True when the Guide button can be read.</summary>
        public static bool GuideAvailable => getStateExAvailable;

        /// <summary>Returns ERROR_SUCCESS when a controller is in the slot.</summary>
        public static uint GetState(int slot, out State state)
        {
            state = default;
            if (!Available) return ERROR_DEVICE_NOT_CONNECTED;

            try
            {
                if (getStateExAvailable)
                {
                    try
                    {
                        return XInputGetStateEx((uint)slot, out state);
                    }
                    catch (EntryPointNotFoundException)
                    {
                        getStateExAvailable = false;
                    }
                }

                return XInputGetState((uint)slot, out state);
            }
            catch (DllNotFoundException)
            {
                Available = false;
                getStateExAvailable = false;
                return ERROR_DEVICE_NOT_CONNECTED;
            }
        }

        public static bool SetVibration(int slot, ushort leftMotor, ushort rightMotor)
        {
            if (!Available) return false;

            Vibration vibration = new Vibration()
            {
                LeftMotorSpeed = leftMotor,
                RightMotorSpeed = rightMotor,
            };

            try
            {
                return XInputSetState((uint)slot, ref vibration) == ERROR_SUCCESS;
            }
            catch (DllNotFoundException)
            {
                Available = false;
                return false;
            }
        }

        public static bool GetCapabilities(int slot, out Capabilities capabilities)
        {
            capabilities = default;
            if (!Available) return false;

            try
            {
                // Flags 0: every device type, not only gamepads
                return XInputGetCapabilities((uint)slot, 0, out capabilities) == ERROR_SUCCESS;
            }
            catch (DllNotFoundException)
            {
                Available = false;
                return false;
            }
        }

        public static bool GetBatteryInformation(int slot, out BatteryInformation information)
        {
            information = default;
            if (!Available) return false;

            try
            {
                return XInputGetBatteryInformation((uint)slot, BATTERY_DEVTYPE_GAMEPAD,
                    out information) == ERROR_SUCCESS;
            }
            catch (DllNotFoundException)
            {
                Available = false;
                return false;
            }
        }
    }
}
