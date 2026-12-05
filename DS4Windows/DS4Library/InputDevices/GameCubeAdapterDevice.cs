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
using System.Text.RegularExpressions;
using System.Threading;

namespace DS4Windows.InputDevices
{
    /// <summary>
    /// One port of a GameCube controller adapter in PC mode (Mayflash and compatible
    /// adapters, USB 0079:1846). The adapter shows one HID collection per port and
    /// the report id is the port number. An empty port keeps sending a perfectly
    /// centered report, which is how a missing controller is told apart.
    ///
    /// Input report: [id] [buttons low] [buttons high] [main X] [main Y] [C Y] [C X] [L] [R] [hat]
    /// Output report: [id] [weak motor] [strong motor] (rumble needs the adapter's power cable)
    /// </summary>
    public class GameCubeAdapterDevice : DS4Device
    {
        public const int VENDOR_ID = 0x0079;
        public const int PRODUCT_ID = 0x1846;

        private const int INPUT_REPORT_LEN = 10;
        private const int OUTPUT_REPORT_LEN = 3;

        // Offsets in the input report
        private const int BUTTONS_LOW = 1;
        private const int BUTTONS_HIGH = 2;
        private const int MAIN_X = 3;
        private const int MAIN_Y = 4;
        private const int C_Y = 5;
        private const int C_X = 6;
        private const int TRIGGER_L = 7;
        private const int TRIGGER_R = 8;
        private const int HAT = 9;

        // Button bits of the 16 bit button word
        private const int BTN_X = 0x0001;
        private const int BTN_A = 0x0002;
        private const int BTN_B = 0x0004;
        private const int BTN_Y = 0x0008;
        private const int BTN_L = 0x0010;
        private const int BTN_R = 0x0020;
        private const int BTN_Z = 0x0080;
        private const int BTN_START = 0x0200;
        private const int BTN_DPAD_UP = 0x1000;
        private const int BTN_DPAD_RIGHT = 0x2000;
        private const int BTN_DPAD_DOWN = 0x4000;
        private const int BTN_DPAD_LEFT = 0x8000;

        private const byte EMPTY_PORT_AXIS = 0x80;
        private const byte HAT_NEUTRAL = 0x08;

        // Stick travel from the center to the gate, in adapter units. A GameCube stick
        // goes about 95 units from its center, worn ones less. Slightly smaller values
        // make sure a full push reaches the full range of the virtual stick
        private const int MAIN_STICK_RANGE = 90;
        private const int C_STICK_RANGE = 85;
        // The analog triggers travel about 210 units before the digital click
        private const int TRIGGER_RANGE = 200;
        private const int TRIGGER_DEADZONE = 3;
        // A resting position further than this from the middle means a stick or a
        // trigger was held when the controller was found. The middle is used instead
        private const int MAX_CENTER_OFFSET = 40;
        private const int MAX_TRIGGER_REST = 0x50;

        // Time a port must keep sending the empty port report before the
        // controller is considered unplugged
        private const long EMPTY_PORT_REMOVAL_MS = 1000;
        // X + Y + Start held this long takes the current stick and trigger positions
        // as their resting positions, like on a GameCube
        private const long RECALIBRATE_HOLD_MS = 3000;

        private const int PROBE_REPORTS = 3;
        private const uint PROBE_READ_TIMEOUT_MS = 50;

        private static readonly Regex collectionRegex = new Regex("&col(\\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private byte[] inputReportBuffer;
        private byte[] outputReportBuffer;
        private int port;

        private bool calibrated;
        private readonly int[] stickCenter = new int[4];
        private readonly int[] triggerRest = new int[2];

        private readonly Stopwatch emptyPortSw = new Stopwatch();
        private readonly Stopwatch recalibrateSw = new Stopwatch();
        private bool recalibrateDone;

        private byte lastWeakMotor;
        private byte lastStrongMotor;
        private bool rumbleWriteFailed;

        /// <summary>
        /// True when the device was removed because its port became empty, and not
        /// because the adapter itself was unplugged
        /// </summary>
        public bool PortEmptied { get; private set; }

        /// <summary>
        /// Adapter port number (1 to 4), 0 if unknown
        /// </summary>
        public int Port { get => port; }

        public override event ReportHandler<EventArgs> Report = null;

        public GameCubeAdapterDevice(HidDevice hidDevice, string disName,
            VidPidFeatureSet featureSet = VidPidFeatureSet.DefaultDS4) :
            base(hidDevice, disName, featureSet)
        {
            synced = true;
            runCalib = false;
        }

        public override void PostInit()
        {
            deviceType = InputDeviceType.GameCube;
            conType = ConnectionType.USB;
            gyroMouseSensSettings = new GyroMouseSens();
            Mac = hDevice.GenerateFakeHwSerial();
            port = PortFromPath(hDevice.DevicePath);
            if (port > 0)
            {
                displayName = $"{displayName} (port {port})";
            }

            inputReportBuffer = new byte[Math.Max(INPUT_REPORT_LEN, (int)hDevice.Capabilities.InputReportByteLength)];
            outputReportBuffer = new byte[Math.Max(OUTPUT_REPORT_LEN, (int)hDevice.Capabilities.OutputReportByteLength)];
            warnInterval = WARN_INTERVAL_USB;

            // Wired controller without a battery
            battery = 100;
            cState.Battery = pState.Battery = 100;
            charging = false;
        }

        /// <summary>
        /// Port number from the HID collection in the device path (…&col02#… is port 2)
        /// </summary>
        public static int PortFromPath(string devicePath)
        {
            Match match = collectionRegex.Match(devicePath ?? string.Empty);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int collection) &&
                collection >= 1 && collection <= 4)
            {
                return collection;
            }

            return 0;
        }

        /// <summary>
        /// An empty port sends no button, centered sticks, released triggers and a
        /// neutral hat. A real controller is never exactly there: its sticks rest off
        /// center and jitter by a unit or two
        /// </summary>
        public static bool IsEmptyPortReport(ReadOnlySpan<byte> report)
        {
            if (report.Length < INPUT_REPORT_LEN)
            {
                return true;
            }

            return report[BUTTONS_LOW] == 0 && report[BUTTONS_HIGH] == 0 &&
                report[MAIN_X] == EMPTY_PORT_AXIS && report[MAIN_Y] == EMPTY_PORT_AXIS &&
                report[C_Y] == EMPTY_PORT_AXIS && report[C_X] == EMPTY_PORT_AXIS &&
                report[TRIGGER_L] == 0 && report[TRIGGER_R] == 0 &&
                (report[HAT] & 0x0F) == HAT_NEUTRAL;
        }

        /// <summary>
        /// Read a few reports from an open port and tell whether a controller is
        /// plugged in it. Takes about 10 ms when one is, up to 150 ms otherwise
        /// </summary>
        public static bool PortHasController(HidDevice device)
        {
            int length = Math.Max(INPUT_REPORT_LEN, (int)device.Capabilities.InputReportByteLength);
            byte[] buffer = new byte[length];
            for (int i = 0; i < PROBE_REPORTS; i++)
            {
                HidDevice.ReadStatus res = device.ReadFile(buffer, PROBE_READ_TIMEOUT_MS);
                if (res == HidDevice.ReadStatus.WaitTimedOut)
                {
                    continue;
                }
                else if (res != HidDevice.ReadStatus.Success)
                {
                    return false;
                }

                if (!IsEmptyPortReport(buffer))
                {
                    return true;
                }
            }

            return false;
        }

        public override bool DisconnectBT(bool callRemoval = false)
        {
            return false; // Wired adapter, fake address
        }

        public override bool DisconnectDongle(bool remove = false)
        {
            return false;
        }

        public override bool DisconnectWireless(bool callRemoval = false)
        {
            return false;
        }

        public override bool IsAlive()
        {
            return !isDisconnecting;
        }

        public override void StartUpdate()
        {
            inputReportErrorCount = 0;

            if (ds4Input == null)
            {
                ds4Input = new Thread(ReadInput);
                ds4Input.Priority = ThreadPriority.AboveNormal;
                ds4Input.Name = "GameCube Input thread: " + Mac;
                ds4Input.IsBackground = true;
                ds4Input.Start();
            }
        }

        protected override void StopOutputUpdate()
        {
            // Make sure the motor does not keep running after DS4Windows lets go
            if (lastWeakMotor != 0 || lastStrongMotor != 0)
            {
                WriteRumble(0, 0);
            }
        }

        private void ReadInput()
        {
            unchecked
            {
                Debouncer = SetupDebouncer();
                firstActive = DateTime.UtcNow;
                hDevice.SetNumInputBuffers(3);
                Queue<long> latencyQueue = new Queue<long>(21); // Set capacity at max + 1 to avoid any resizing
                int tempLatencyCount = 0;
                long latencySum = 0;
                long oldtime = Stopwatch.GetTimestamp();
                long curtime;
                long testelapsed;
                double elapsedDeltaTime;
                timeoutEvent = false;
                ds4InactiveFrame = true;
                idleInput = true;

                while (!exitInputThread)
                {
                    readWaitEv.Set();

                    HidDevice.ReadStatus res = hDevice.ReadFile(inputReportBuffer);
                    if (res != HidDevice.ReadStatus.Success)
                    {
                        // Adapter unplugged, or DS4Windows is closing the device
                        readWaitEv.Reset();
                        exitInputThread = true;
                        StopOutputUpdate();
                        isDisconnecting = true;
                        RunRemoval();
                        continue;
                    }

                    readWaitEv.Wait();
                    readWaitEv.Reset();

                    if (IsEmptyPortReport(inputReportBuffer))
                    {
                        if (!emptyPortSw.IsRunning)
                        {
                            emptyPortSw.Restart();
                        }
                        else if (emptyPortSw.ElapsedMilliseconds >= EMPTY_PORT_REMOVAL_MS)
                        {
                            // Controller unplugged from the adapter. The port is watched
                            // again so the controller comes back when it is plugged in
                            AppLogger.LogToGui($"GameCube controller unplugged from adapter port {port}", false);
                            PortEmptied = true;
                            exitInputThread = true;
                            // The adapter would keep the motor running for the next controller
                            StopOutputUpdate();
                            isDisconnecting = true;
                            RunRemoval();
                            continue;
                        }

                        // Do not apply the empty report: it would release everything
                        // for a moment if the reading is a fluke
                        continue;
                    }
                    else if (emptyPortSw.IsRunning)
                    {
                        emptyPortSw.Reset();
                    }

                    curtime = Stopwatch.GetTimestamp();
                    testelapsed = curtime - oldtime;
                    lastTimeElapsedDouble = testelapsed * (1.0 / Stopwatch.Frequency) * 1000.0;
                    lastTimeElapsed = (long)lastTimeElapsedDouble;
                    elapsedDeltaTime = lastTimeElapsedDouble * .001;
                    oldtime = curtime;

                    if (tempLatencyCount >= 20)
                    {
                        latencySum -= latencyQueue.Dequeue();
                        tempLatencyCount--;
                    }

                    latencySum += lastTimeElapsed;
                    latencyQueue.Enqueue(lastTimeElapsed);
                    tempLatencyCount++;
                    Latency = latencySum / (double)tempLatencyCount;

                    utcNow = DateTime.UtcNow; // timestamp with UTC in case system time zone changes
                    cState.PacketCounter = pState.PacketCounter + 1;
                    // DS4 Frame Counter range is [0-127]
                    cState.FrameCounter = (byte)(cState.PacketCounter % 128);
                    cState.ReportTimeStamp = utcNow;
                    cState.elapsedTime = elapsedDeltaTime;
                    cState.totalMicroSec = pState.totalMicroSec + (uint)(elapsedDeltaTime * 1000000);
                    cState.Battery = (byte)battery;

                    if (!calibrated)
                    {
                        Calibrate(inputReportBuffer, stickCenter, triggerRest);
                        calibrated = true;
                    }

                    ParseReport(inputReportBuffer, stickCenter, triggerRest, cState);
                    CheckRecalibrate(inputReportBuffer);

                    if (idleTimeout == 0)
                    {
                        lastActive = utcNow;
                    }
                    else
                    {
                        idleInput = isDS4Idle();
                        if (!idleInput)
                        {
                            lastActive = utcNow;
                        }
                    }

                    if (fireReport)
                    {
                        Report?.Invoke(this, EventArgs.Empty);
                    }

                    UpdateRumble();

                    if (!string.IsNullOrEmpty(error))
                    {
                        error = string.Empty;
                    }

                    cState.CopyTo(pState);

                    if (hasInputEvts)
                    {
                        lock (eventQueueLock)
                        {
                            for (int actInd = 0, actLen = eventQueue.Count; actInd < actLen; actInd++)
                            {
                                eventQueue.Dequeue().Invoke();
                            }

                            hasInputEvts = false;
                        }
                    }
                }
            }

            timeoutExecuted = true;
        }

        /// <summary>
        /// Take the current position of the sticks and triggers as their rest
        /// position. The adapter sends raw values without the controller's own
        /// calibration, so a stick at rest is a few units off center
        /// </summary>
        /// <param name="stickCenter">Main X, main Y, C X, C Y</param>
        /// <param name="triggerRest">L, R</param>
        public static void Calibrate(ReadOnlySpan<byte> report, Span<int> stickCenter, Span<int> triggerRest)
        {
            stickCenter[0] = RestOrMiddle(report[MAIN_X]);
            stickCenter[1] = RestOrMiddle(report[MAIN_Y]);
            stickCenter[2] = RestOrMiddle(report[C_X]);
            stickCenter[3] = RestOrMiddle(report[C_Y]);
            triggerRest[0] = report[TRIGGER_L] <= MAX_TRIGGER_REST ? report[TRIGGER_L] : 0;
            triggerRest[1] = report[TRIGGER_R] <= MAX_TRIGGER_REST ? report[TRIGGER_R] : 0;
        }

        private static int RestOrMiddle(byte value)
        {
            return Math.Abs(value - EMPTY_PORT_AXIS) <= MAX_CENTER_OFFSET ? value : EMPTY_PORT_AXIS;
        }

        private void CheckRecalibrate(byte[] report)
        {
            int buttons = report[BUTTONS_LOW] | (report[BUTTONS_HIGH] << 8);
            const int combo = BTN_X | BTN_Y | BTN_START;
            if ((buttons & combo) == combo)
            {
                if (!recalibrateSw.IsRunning)
                {
                    recalibrateSw.Restart();
                    recalibrateDone = false;
                }
                else if (!recalibrateDone && recalibrateSw.ElapsedMilliseconds >= RECALIBRATE_HOLD_MS)
                {
                    Calibrate(report, stickCenter, triggerRest);
                    recalibrateDone = true;
                    AppLogger.LogToGui($"GameCube controller on adapter port {port}: sticks and triggers recalibrated", false);
                }
            }
            else if (recalibrateSw.IsRunning)
            {
                recalibrateSw.Reset();
            }
        }

        /// <summary>
        /// Fill a DS4 state from an input report of a port with a controller
        /// </summary>
        public static void ParseReport(ReadOnlySpan<byte> report, ReadOnlySpan<int> stickCenter,
            ReadOnlySpan<int> triggerRest, DS4State cState)
        {
            int buttons = report[BUTTONS_LOW] | (report[BUTTONS_HIGH] << 8);

            // Same meaning as on an Xbox controller: A confirms, B goes back
            cState.Cross = (buttons & BTN_A) != 0;
            cState.Circle = (buttons & BTN_B) != 0;
            cState.Square = (buttons & BTN_X) != 0;
            cState.Triangle = (buttons & BTN_Y) != 0;
            cState.R1 = (buttons & BTN_Z) != 0;
            cState.Options = (buttons & BTN_START) != 0;

            cState.DpadUp = (buttons & BTN_DPAD_UP) != 0;
            cState.DpadRight = (buttons & BTN_DPAD_RIGHT) != 0;
            cState.DpadDown = (buttons & BTN_DPAD_DOWN) != 0;
            cState.DpadLeft = (buttons & BTN_DPAD_LEFT) != 0;

            // Main stick: up is the low value, like a DS4
            cState.LX = ScaleAxis(report[MAIN_X] - stickCenter[0], MAIN_STICK_RANGE);
            cState.LY = ScaleAxis(report[MAIN_Y] - stickCenter[1], MAIN_STICK_RANGE);
            // The adapter sends both C stick axes the other way round
            cState.RX = ScaleAxis(stickCenter[2] - report[C_X], C_STICK_RANGE);
            cState.RY = ScaleAxis(stickCenter[3] - report[C_Y], C_STICK_RANGE);

            // The digital click at the end of the travel means fully pressed
            cState.L2 = (buttons & BTN_L) != 0 ? (byte)255 : ScaleTrigger(report[TRIGGER_L] - triggerRest[0]);
            cState.R2 = (buttons & BTN_R) != 0 ? (byte)255 : ScaleTrigger(report[TRIGGER_R] - triggerRest[1]);
            cState.L2Raw = cState.L2;
            cState.R2Raw = cState.R2;
            cState.L2Btn = cState.L2 > 0;
            cState.R2Btn = cState.R2 > 0;
        }

        private static byte ScaleAxis(int offset, int range)
        {
            int value = 128 + offset * 128 / range;
            return (byte)Math.Clamp(value, 0, 255);
        }

        private static byte ScaleTrigger(int travel)
        {
            if (travel <= TRIGGER_DEADZONE)
            {
                return 0;
            }

            int value = (travel - TRIGGER_DEADZONE) * 255 / (TRIGGER_RANGE - TRIGGER_DEADZONE);
            return (byte)Math.Min(value, 255);
        }

        private void UpdateRumble()
        {
            MergeStates();

            // The GameCube motor is either on or off. The adapter is sent both
            // strengths and decides
            byte weak = currentHap.rumbleState.RumbleMotorStrengthRightLightFast;
            byte strong = currentHap.rumbleState.RumbleMotorStrengthLeftHeavySlow;
            if (weak != lastWeakMotor || strong != lastStrongMotor)
            {
                WriteRumble(weak, strong);
            }

            currentHap.dirty = false;
        }

        private void WriteRumble(byte weak, byte strong)
        {
            lastWeakMotor = weak;
            lastStrongMotor = strong;
            if (rumbleWriteFailed || port <= 0)
            {
                return;
            }

            Array.Clear(outputReportBuffer, 0, outputReportBuffer.Length);
            outputReportBuffer[0] = (byte)port;
            outputReportBuffer[1] = weak;
            outputReportBuffer[2] = strong;
            if (!hDevice.WriteOutputReportViaInterrupt(outputReportBuffer, READ_STREAM_TIMEOUT) && !exitInputThread)
            {
                // Some adapters have no rumble output. Do not retry on every change
                rumbleWriteFailed = true;
                AppLogger.LogToGui($"GameCube adapter port {port} refused the rumble command. Rumble is turned off for this controller", false);
            }
        }
    }
}
