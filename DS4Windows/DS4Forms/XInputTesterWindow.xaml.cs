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
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using DS4Windows;
using DS4WinWPF.DS4Control;
using Strings = DS4WinWPF.Translations.Strings;

namespace DS4WinWPF.DS4Forms
{
    /// <summary>
    /// Shows the four XInput slots as games see them, which one belongs to
    /// DS4Windows, their live inputs, and tests the rumble.
    /// </summary>
    public partial class XInputTesterWindow : Window
    {
        private const int POLL_INTERVAL_MS = 16;
        // Polling an empty slot is slow in XInput: Microsoft advises to only
        // look for new controllers every now and then.
        private const int EMPTY_SLOT_CHECK_MS = 1000;
        private const int INFO_REFRESH_MS = 1000;
        private const double TWO_COLUMNS_MIN_WIDTH = 820;

        private readonly XInputPadControl[] pads = new XInputPadControl[XInputMethods.SLOT_COUNT];
        private readonly bool[] connected = new bool[XInputMethods.SLOT_COUNT];
        private readonly long[] nextEmptyCheck = new long[XInputMethods.SLOT_COUNT];
        private readonly XInputMethods.Capabilities?[] capabilities =
            new XInputMethods.Capabilities?[XInputMethods.SLOT_COUNT];
        private readonly DispatcherTimer pollTimer;
        private long nextInfoRefresh;

        public XInputTesterWindow()
        {
            InitializeComponent();

            for (int i = 0; i < pads.Length; i++)
            {
                XInputPadControl pad = new XInputPadControl(i)
                {
                    Margin = new Thickness(0, 0, 12, 12),
                };
                pads[i] = pad;
                slotsGrid.Children.Add(pad);
            }

            pollTimer = new DispatcherTimer(DispatcherPriority.Input)
            {
                Interval = TimeSpan.FromMilliseconds(POLL_INTERVAL_MS),
            };
            pollTimer.Tick += PollTimer_Tick;

            SizeChanged += (sender, e) =>
            {
                slotsGrid.Columns = e.NewSize.Width >= TWO_COLUMNS_MIN_WIDTH ? 2 : 1;
            };
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            Poll();
            pollTimer.Start();
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            pollTimer.Stop();
            foreach (XInputPadControl pad in pads)
            {
                pad.StopRumble();
            }
        }

        private void PollTimer_Tick(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized) return;
            Poll();
        }

        private void Poll()
        {
            long now = Environment.TickCount64;
            bool slotsChanged = false;

            for (int slot = 0; slot < XInputMethods.SLOT_COUNT; slot++)
            {
                if (!connected[slot] && now < nextEmptyCheck[slot]) continue;

                bool isConnected = XInputMethods.GetState(slot, out XInputMethods.State state) ==
                    XInputMethods.ERROR_SUCCESS;
                if (isConnected != connected[slot])
                {
                    connected[slot] = isConnected;
                    capabilities[slot] = null;
                    pads[slot].SetConnected(isConnected);
                    slotsChanged = true;
                }

                if (isConnected)
                {
                    pads[slot].ShowGamepad(state.Gamepad);
                }
                else
                {
                    nextEmptyCheck[slot] = now + EMPTY_SLOT_CHECK_MS;
                }
            }

            if (slotsChanged || now >= nextInfoRefresh)
            {
                nextInfoRefresh = now + INFO_REFRESH_MS;
                RefreshInfo();
            }
        }

        private void RefreshInfo()
        {
            List<VirtualXInputPad> virtualPads = GetVirtualPads(out bool serviceRunning);

            int connectedCount = 0;
            for (int slot = 0; slot < XInputMethods.SLOT_COUNT; slot++)
            {
                if (!connected[slot]) continue;
                connectedCount++;

                XInputSlotOwnerKind owner = XInputSlotOwners.Resolve(slot, true, virtualPads,
                    out VirtualXInputPad virtualPad);
                pads[slot].ShowInfo(OwnerText(owner, virtualPad), DetailsText(slot));
            }

            summaryText.Text = string.Format(Strings.XInputTester_Summary, connectedCount, virtualPads.Count);

            string note = string.Empty;
            if (!serviceRunning)
            {
                note = Strings.XInputTester_ServiceStopped;
            }
            else if (virtualPads.Count == 0)
            {
                // Expected with the DS4 output or with virtual controllers turned off
                note = Strings.XInputTester_NoVirtualPad;
            }

            List<string> warnings = new List<string>();
            if (!XInputMethods.Available)
            {
                warnings.Add(Strings.XInputTester_NotAvailable);
            }

            int beyond = XInputSlotOwners.CountBeyondXInput(virtualPads);
            if (beyond > 0)
            {
                warnings.Add(string.Format(Strings.XInputTester_BeyondFourSlots, beyond));
            }

            ShowLine(noteText, note);
            ShowLine(warningText, string.Join(Environment.NewLine, warnings));
        }

        private static void ShowLine(System.Windows.Controls.TextBlock textBlock, string text)
        {
            if (textBlock.Text != text) textBlock.Text = text;
            textBlock.Visibility = string.IsNullOrEmpty(text) ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Virtual Xbox 360 controllers DS4Windows has plugged in right now.
        /// </summary>
        private static List<VirtualXInputPad> GetVirtualPads(out bool serviceRunning)
        {
            List<VirtualXInputPad> result = new List<VirtualXInputPad>();
            ControlService hub = App.rootHub;
            serviceRunning = hub != null && hub.running;
            if (hub?.OutputslotMan == null) return result;

            foreach (OutSlotDevice slotDevice in hub.OutputslotMan.OutputSlots)
            {
                // Read once: the service thread can unplug it at any time
                if (slotDevice?.OutputDevice is Xbox360OutDevice x360 &&
                    slotDevice.CurrentAttachedStatus == OutSlotDevice.AttachedStatus.Attached)
                {
                    result.Add(new VirtualXInputPad(x360.XinputSlotNum, slotDevice.Index,
                        slotDevice.InputIndex, slotDevice.InputDisplayString));
                }
            }

            return result;
        }

        private static string OwnerText(XInputSlotOwnerKind owner, VirtualXInputPad virtualPad)
        {
            switch (owner)
            {
                case XInputSlotOwnerKind.DS4Windows:
                    if (virtualPad.InputIndex < 0)
                    {
                        return string.Format(Strings.XInputTester_OwnerDS4WindowsUnbound,
                            virtualPad.OutputSlot + 1);
                    }

                    string text = string.Format(Strings.XInputTester_OwnerDS4Windows,
                        virtualPad.InputIndex + 1);
                    return string.IsNullOrEmpty(virtualPad.InputName) ? text : $"{text} ({virtualPad.InputName})";
                case XInputSlotOwnerKind.Other:
                    return Strings.XInputTester_OwnerOther;
                case XInputSlotOwnerKind.Unknown:
                    return Strings.XInputTester_OwnerUnknown;
                default:
                    return string.Empty;
            }
        }

        private string DetailsText(int slot)
        {
            if (capabilities[slot] == null &&
                XInputMethods.GetCapabilities(slot, out XInputMethods.Capabilities caps))
            {
                capabilities[slot] = caps;
            }

            List<string> parts = new List<string>();
            bool wireless = false;
            if (capabilities[slot] is XInputMethods.Capabilities knownCaps)
            {
                parts.Add(SubTypeText(knownCaps.SubType));
                wireless = knownCaps.Flags.HasFlag(XInputMethods.CapabilityFlags.Wireless);
            }

            if (XInputMethods.GetBatteryInformation(slot, out XInputMethods.BatteryInformation battery) &&
                battery.BatteryType != XInputMethods.BatteryType.Disconnected)
            {
                if (battery.BatteryType == XInputMethods.BatteryType.Wired)
                {
                    parts.Add(Strings.XInputTester_Wired);
                }
                else if (battery.BatteryType == XInputMethods.BatteryType.Unknown)
                {
                    parts.Add(Strings.XInputTester_Wireless);
                }
                else
                {
                    parts.Add(string.Format(Strings.XInputTester_WirelessBattery,
                        BatteryLevelText(battery.BatteryLevel)));
                }
            }
            else if (wireless)
            {
                parts.Add(Strings.XInputTester_Wireless);
            }

            return string.Join(" · ", parts);
        }

        private static string SubTypeText(XInputMethods.DeviceSubType subType)
        {
            switch (subType)
            {
                case XInputMethods.DeviceSubType.Gamepad: return Strings.XInputTester_TypeGamepad;
                case XInputMethods.DeviceSubType.Wheel: return Strings.XInputTester_TypeWheel;
                case XInputMethods.DeviceSubType.ArcadeStick: return Strings.XInputTester_TypeArcadeStick;
                case XInputMethods.DeviceSubType.FlightStick: return Strings.XInputTester_TypeFlightStick;
                case XInputMethods.DeviceSubType.DancePad: return Strings.XInputTester_TypeDancePad;
                case XInputMethods.DeviceSubType.Guitar:
                case XInputMethods.DeviceSubType.GuitarAlternate:
                case XInputMethods.DeviceSubType.GuitarBass: return Strings.XInputTester_TypeGuitar;
                case XInputMethods.DeviceSubType.DrumKit: return Strings.XInputTester_TypeDrumKit;
                case XInputMethods.DeviceSubType.ArcadePad: return Strings.XInputTester_TypeArcadePad;
                default: return Strings.XInputTester_TypeOther;
            }
        }

        private static string BatteryLevelText(XInputMethods.BatteryLevel level)
        {
            switch (level)
            {
                case XInputMethods.BatteryLevel.Empty: return Strings.XInputTester_BatteryEmpty;
                case XInputMethods.BatteryLevel.Low: return Strings.XInputTester_BatteryLow;
                case XInputMethods.BatteryLevel.Medium: return Strings.XInputTester_BatteryMedium;
                default: return Strings.XInputTester_BatteryFull;
            }
        }
    }
}
