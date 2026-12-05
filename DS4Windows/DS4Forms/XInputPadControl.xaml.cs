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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using DS4Windows;
using Buttons = DS4Windows.XInputMethods.Buttons;

namespace DS4WinWPF.DS4Forms
{
    /// <summary>
    /// One XInput slot in the XInput Tester: who owns it and its live inputs.
    /// </summary>
    public partial class XInputPadControl : UserControl
    {
        private const int RUMBLE_DURATION_MS = 700;
        private const double STICK_CENTER = 32.0;
        private const double STICK_DOT_RADIUS = 7.0;
        private const double STICK_TRAVEL = STICK_CENTER - STICK_DOT_RADIUS;

        private readonly int slot;
        private readonly (Border key, Buttons flag)[] keys;
        private readonly ScaleTransform ltScale = new ScaleTransform(0.0, 1.0);
        private readonly ScaleTransform rtScale = new ScaleTransform(0.0, 1.0);
        private readonly DispatcherTimer rumbleTimer;

        private bool connected;
        private bool rumbling;
        // Last values put on screen, to only touch what changed
        private Buttons shownButtons;
        private byte shownLT;
        private byte shownRT;
        private short shownLX;
        private short shownLY;
        private short shownRX;
        private short shownRY;

        public int Slot => slot;

        public XInputPadControl(int slot)
        {
            InitializeComponent();

            this.slot = slot;
            slotTitle.Text = string.Format(Translations.Strings.XInputTester_Slot, slot + 1);

            keys = new (Border, Buttons)[]
            {
                (aKey, Buttons.A), (bKey, Buttons.B), (xKey, Buttons.X), (yKey, Buttons.Y),
                (lbKey, Buttons.LeftShoulder), (rbKey, Buttons.RightShoulder),
                (backKey, Buttons.Back), (startKey, Buttons.Start), (guideKey, Buttons.Guide),
                (upKey, Buttons.DPadUp), (downKey, Buttons.DPadDown),
                (leftKey, Buttons.DPadLeft), (rightKey, Buttons.DPadRight),
            };

            ltFill.RenderTransform = ltScale;
            rtFill.RenderTransform = rtScale;

            if (!XInputMethods.GuideAvailable)
            {
                guideKey.Visibility = Visibility.Collapsed;
            }

            rumbleTimer = new DispatcherTimer()
            {
                Interval = TimeSpan.FromMilliseconds(RUMBLE_DURATION_MS),
            };
            rumbleTimer.Tick += (sender, e) => StopRumble();

            ShowGamepad(default, force: true);
        }

        public void SetConnected(bool connected)
        {
            this.connected = connected;

            statusDot.SetResourceReference(Shape.FillProperty,
                connected ? "SuccessTextColor" : "Modern.DisabledText");
            statusText.Text = connected ? Translations.Strings.XInputTester_Connected :
                Translations.Strings.XInputTester_NotConnected;
            padRoot.Opacity = connected ? 1.0 : 0.35;
            strongRumbleBtn.IsEnabled = connected;
            weakRumbleBtn.IsEnabled = connected;

            if (!connected)
            {
                rumbleTimer.Stop();
                rumbling = false;
                ShowGamepad(default);
                ShowInfo(string.Empty, string.Empty);
            }
        }

        public void ShowInfo(string owner, string details)
        {
            // A space keeps the line height so the card does not jump
            string ownerLine = string.IsNullOrEmpty(owner) ? " " : owner;
            string detailsLine = string.IsNullOrEmpty(details) ? " " : details;
            if (ownerText.Text != ownerLine) ownerText.Text = ownerLine;
            if (detailsText.Text != detailsLine) detailsText.Text = detailsLine;
        }

        public void ShowGamepad(in XInputMethods.Gamepad pad, bool force = false)
        {
            Buttons changed = force ? (Buttons)0xFFFF : pad.Buttons ^ shownButtons;
            if (changed != Buttons.None)
            {
                foreach ((Border key, Buttons flag) in keys)
                {
                    if ((changed & flag) != 0)
                    {
                        SetLit(key, (pad.Buttons & flag) != 0);
                    }
                }

                if ((changed & Buttons.LeftThumb) != 0)
                {
                    SetStickPressed(leftStickRing, (pad.Buttons & Buttons.LeftThumb) != 0);
                }

                if ((changed & Buttons.RightThumb) != 0)
                {
                    SetStickPressed(rightStickRing, (pad.Buttons & Buttons.RightThumb) != 0);
                }

                shownButtons = pad.Buttons;
            }

            if (force || pad.LeftTrigger != shownLT)
            {
                shownLT = pad.LeftTrigger;
                ltScale.ScaleX = shownLT / 255.0;
                ltValue.Text = shownLT.ToString().PadLeft(3);
            }

            if (force || pad.RightTrigger != shownRT)
            {
                shownRT = pad.RightTrigger;
                rtScale.ScaleX = shownRT / 255.0;
                rtValue.Text = shownRT.ToString().PadLeft(3);
            }

            if (force || pad.ThumbLX != shownLX || pad.ThumbLY != shownLY)
            {
                shownLX = pad.ThumbLX;
                shownLY = pad.ThumbLY;
                PlaceStick(leftStickDot, leftStickValue, shownLX, shownLY);
            }

            if (force || pad.ThumbRX != shownRX || pad.ThumbRY != shownRY)
            {
                shownRX = pad.ThumbRX;
                shownRY = pad.ThumbRY;
                PlaceStick(rightStickDot, rightStickValue, shownRX, shownRY);
            }
        }

        public void StopRumble()
        {
            rumbleTimer.Stop();
            if (rumbling)
            {
                rumbling = false;
                XInputMethods.SetVibration(slot, 0, 0);
            }
        }

        private void StartRumble(ushort leftMotor, ushort rightMotor)
        {
            if (!connected) return;

            rumbleTimer.Stop();
            rumbling = XInputMethods.SetVibration(slot, leftMotor, rightMotor);
            if (rumbling)
            {
                rumbleTimer.Start();
            }
        }

        private void StrongRumbleBtn_Click(object sender, RoutedEventArgs e)
        {
            // Left motor: the heavy, low frequency one
            StartRumble(ushort.MaxValue, 0);
        }

        private void WeakRumbleBtn_Click(object sender, RoutedEventArgs e)
        {
            // Right motor: the light, high frequency one
            StartRumble(0, ushort.MaxValue);
        }

        private static void SetLit(Border key, bool lit)
        {
            key.SetResourceReference(Border.BackgroundProperty, lit ? "AccentColor" : "Modern.ControlFill");
            key.SetResourceReference(Border.BorderBrushProperty, lit ? "AccentColor" : "Modern.ControlStroke");
            if (key.Child is TextBlock text)
            {
                text.SetResourceReference(TextBlock.ForegroundProperty, lit ? "Modern.OnAccent" : "ForegroundColor");
            }
        }

        private static void SetStickPressed(Ellipse ring, bool pressed)
        {
            ring.SetResourceReference(Shape.StrokeProperty, pressed ? "AccentColor" : "Modern.ControlStroke");
            ring.SetResourceReference(Shape.FillProperty, pressed ? "Modern.Selection" : "Modern.ControlFill");
            ring.StrokeThickness = pressed ? 3.0 : 1.5;
        }

        private static void PlaceStick(Ellipse dot, TextBlock valueText, short x, short y)
        {
            // XInput Y goes up, the screen Y goes down
            double left = STICK_CENTER + (x / 32768.0) * STICK_TRAVEL - STICK_DOT_RADIUS;
            double top = STICK_CENTER - (y / 32768.0) * STICK_TRAVEL - STICK_DOT_RADIUS;
            Canvas.SetLeft(dot, left);
            Canvas.SetTop(dot, top);
            valueText.Text = $"{x,6} {y,6}";
        }
    }
}
