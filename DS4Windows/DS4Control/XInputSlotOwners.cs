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

using System.Collections.Generic;

namespace DS4Windows
{
    /// <summary>
    /// A virtual Xbox 360 controller plugged in by DS4Windows.
    /// </summary>
    /// <param name="XInputSlot">0-based XInput slot, or -1 when ViGEmBus could not tell</param>
    /// <param name="OutputSlot">0-based DS4Windows output slot</param>
    /// <param name="InputIndex">0-based controller feeding it, or -1 when none</param>
    /// <param name="InputName">Name and MAC address of that controller, or empty</param>
    public readonly record struct VirtualXInputPad(int XInputSlot, int OutputSlot, int InputIndex,
        string InputName = "");

    public enum XInputSlotOwnerKind
    {
        /// <summary>Nothing in the slot.</summary>
        Empty,
        /// <summary>A virtual controller of DS4Windows.</summary>
        DS4Windows,
        /// <summary>A real Xbox controller or a virtual one from another program.</summary>
        Other,
        /// <summary>Could be DS4Windows: some of its virtual controllers have no known slot.</summary>
        Unknown,
    }

    public static class XInputSlotOwners
    {
        /// <summary>
        /// Tells who owns an XInput slot from the virtual controllers DS4Windows
        /// has plugged in. <paramref name="pad"/> is set when the owner is DS4Windows.
        /// </summary>
        public static XInputSlotOwnerKind Resolve(int slot, bool connected,
            IReadOnlyList<VirtualXInputPad> pads, out VirtualXInputPad pad)
        {
            pad = default;
            if (!connected)
            {
                return XInputSlotOwnerKind.Empty;
            }

            bool someSlotUnknown = false;
            foreach (VirtualXInputPad tempPad in pads)
            {
                if (tempPad.XInputSlot == slot)
                {
                    pad = tempPad;
                    return XInputSlotOwnerKind.DS4Windows;
                }

                if (tempPad.XInputSlot < 0)
                {
                    someSlotUnknown = true;
                }
            }

            return someSlotUnknown ? XInputSlotOwnerKind.Unknown : XInputSlotOwnerKind.Other;
        }

        /// <summary>
        /// Counts the virtual controllers whose slot is known to be past the
        /// last XInput slot: XInput games cannot see them.
        /// </summary>
        public static int CountBeyondXInput(IReadOnlyList<VirtualXInputPad> pads)
        {
            int count = 0;
            foreach (VirtualXInputPad pad in pads)
            {
                if (pad.XInputSlot >= XInputMethods.SLOT_COUNT)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
