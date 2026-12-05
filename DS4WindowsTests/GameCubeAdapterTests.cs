using System;
using DS4Windows;
using DS4Windows.InputDevices;

namespace DS4WindowsTests
{
    /// <summary>
    /// Reports below were recorded from a GameCube controller on port 1 of a
    /// Mayflash compatible adapter in PC mode (USB 0079:1846)
    /// </summary>
    [TestClass]
    public class GameCubeAdapterTests
    {
        private static readonly byte[] RestReport = Hex("01 00 00 7C 84 7F 79 1F 23 08");

        private static byte[] Hex(string text)
        {
            return Convert.FromHexString(text.Replace(" ", ""));
        }

        private static DS4State Parse(string report)
        {
            int[] stickCenter = new int[4];
            int[] triggerRest = new int[2];
            GameCubeAdapterDevice.Calibrate(RestReport, stickCenter, triggerRest);

            DS4State state = new DS4State();
            GameCubeAdapterDevice.ParseReport(Hex(report), stickCenter, triggerRest, state);
            return state;
        }

        [TestMethod]
        public void EmptyPortReportIsRecognized()
        {
            Assert.IsTrue(GameCubeAdapterDevice.IsEmptyPortReport(Hex("02 00 00 80 80 80 80 00 00 08")));
        }

        [TestMethod]
        public void ControllerAtRestIsNotAnEmptyPort()
        {
            Assert.IsFalse(GameCubeAdapterDevice.IsEmptyPortReport(RestReport));
            Assert.IsFalse(GameCubeAdapterDevice.IsEmptyPortReport(Hex("01 00 00 7C 84 80 7A 1E 23 08")));
        }

        [TestMethod]
        public void ButtonOnCenteredControllerIsNotAnEmptyPort()
        {
            Assert.IsFalse(GameCubeAdapterDevice.IsEmptyPortReport(Hex("01 02 00 80 80 80 80 00 00 08")));
        }

        [TestMethod]
        public void ShortReportCountsAsEmpty()
        {
            Assert.IsTrue(GameCubeAdapterDevice.IsEmptyPortReport(Hex("01 02 00 7C")));
        }

        [TestMethod]
        public void PortComesFromTheHidCollection()
        {
            Assert.AreEqual(1, GameCubeAdapterDevice.PortFromPath(
                @"\\?\hid#vid_0079&pid_1846&col01#7&39007d20&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
            Assert.AreEqual(3, GameCubeAdapterDevice.PortFromPath(
                @"\\?\hid#vid_0079&pid_1846&col03#7&39007d20&0&0002#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
            Assert.AreEqual(0, GameCubeAdapterDevice.PortFromPath(
                @"\\?\hid#vid_054c&pid_09cc#7&1f882a25&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}"));
        }

        [TestMethod]
        public void AdapterPathIsRecognizedBeforeOpening()
        {
            Assert.IsTrue(ConnectionHelpers.TryParseVidPid(
                @"\\?\hid#vid_0079&pid_1846&col02#7&39007d20&0&0001#{4d1e55b2-f16f-11cf-88cb-001111000030}",
                out int vid, out int pid));
            Assert.AreEqual(GameCubeAdapterDevice.VENDOR_ID, vid);
            Assert.AreEqual(GameCubeAdapterDevice.PRODUCT_ID, pid);
        }

        [TestMethod]
        public void RestPositionIsCentered()
        {
            DS4State state = Parse("01 00 00 7C 84 7F 79 1F 23 08");
            Assert.AreEqual(128, state.LX);
            Assert.AreEqual(128, state.LY);
            Assert.AreEqual(128, state.RX);
            Assert.AreEqual(128, state.RY);
            Assert.AreEqual(0, state.L2);
            Assert.AreEqual(0, state.R2);
            Assert.IsFalse(state.L2Btn);
        }

        [TestMethod]
        public void TriggerJitterAtRestIsIgnored()
        {
            DS4State state = Parse("01 00 00 7C 84 7F 79 1E 24 08");
            Assert.AreEqual(0, state.L2);
            Assert.AreEqual(0, state.R2);
        }

        [TestMethod]
        public void FaceButtonsKeepTheirMeaning()
        {
            Assert.IsTrue(Parse("01 02 00 7C 84 7F 79 1F 23 08").Cross, "A");
            Assert.IsTrue(Parse("01 04 00 7C 84 7F 79 1F 23 08").Circle, "B");
            Assert.IsTrue(Parse("01 01 00 7C 84 7F 79 1F 23 08").Square, "X");
            Assert.IsTrue(Parse("01 08 00 7C 84 7F 79 1F 23 08").Triangle, "Y");
            Assert.IsTrue(Parse("01 80 00 7C 84 7F 79 1F 23 08").R1, "Z");
            Assert.IsTrue(Parse("01 00 02 7C 84 7F 79 1F 23 08").Options, "Start");
        }

        [TestMethod]
        public void OnlyThePressedButtonIsSet()
        {
            DS4State state = Parse("01 02 00 7C 84 7F 79 1F 23 08");
            Assert.IsFalse(state.Circle);
            Assert.IsFalse(state.Square);
            Assert.IsFalse(state.Triangle);
            Assert.IsFalse(state.R1);
            Assert.IsFalse(state.L1);
            Assert.IsFalse(state.Options);
        }

        [TestMethod]
        public void DpadComesFromTheButtonWord()
        {
            Assert.IsTrue(Parse("01 00 10 7C 84 7F 79 1F 23 00").DpadUp);
            Assert.IsTrue(Parse("01 00 20 7C 84 7F 79 1F 23 02").DpadRight);
            Assert.IsTrue(Parse("01 00 40 7C 84 7F 79 1F 23 04").DpadDown);
            Assert.IsTrue(Parse("01 00 80 7C 84 7F 79 1F 23 06").DpadLeft);
        }

        [TestMethod]
        public void MainStickFullPushReachesTheEdges()
        {
            Assert.AreEqual(0, Parse("01 00 00 7C 1D 7F 79 1F 23 08").LY, "up");
            Assert.AreEqual(255, Parse("01 00 00 E1 84 7F 79 1F 23 08").LX, "right");
            Assert.AreEqual(255, Parse("01 00 00 7C E1 7F 79 1F 23 08").LY, "down");
            Assert.AreEqual(0, Parse("01 00 00 1C 84 7F 79 1F 23 08").LX, "left");
        }

        [TestMethod]
        public void MainStickHalfPushIsProportional()
        {
            DS4State state = Parse("01 00 00 7C 47 7F 79 1F 23 08");
            Assert.IsTrue(state.LY > 20 && state.LY < 60, $"LY {state.LY}");
            Assert.AreEqual(128, state.LX);
        }

        [TestMethod]
        public void CStickAxesAreTurnedTheRightWay()
        {
            // Recorded: C stick up raises byte 5, C stick right lowers byte 6
            Assert.AreEqual(0, Parse("01 00 00 7C 84 DD 79 1F 23 08").RY, "up");
            Assert.AreEqual(255, Parse("01 00 00 7C 84 7F 1D 1F 23 08").RX, "right");
            Assert.AreEqual(255, Parse("01 00 00 7C 84 23 79 1F 23 08").RY, "down");
            Assert.AreEqual(0, Parse("01 00 00 7C 84 7F D6 1F 23 08").RX, "left");
        }

        [TestMethod]
        public void TriggerClickMeansFullyPressed()
        {
            DS4State state = Parse("01 20 00 7C 85 7E 7A 1C F3 08");
            Assert.AreEqual(255, state.R2);
            Assert.IsTrue(state.R2Btn);

            state = Parse("01 10 00 7C 84 7F 79 F1 23 08");
            Assert.AreEqual(255, state.L2);
        }

        [TestMethod]
        public void AnalogTriggerIsProportional()
        {
            DS4State state = Parse("01 00 00 7C 85 7F 7A 6A 23 08");
            Assert.IsTrue(state.L2 > 70 && state.L2 < 120, $"L2 {state.L2}");
            Assert.IsTrue(state.L2Btn);
            Assert.AreEqual(0, state.R2);
        }

        [TestMethod]
        public void StickHeldAtStartupFallsBackToTheMiddle()
        {
            int[] stickCenter = new int[4];
            int[] triggerRest = new int[2];
            GameCubeAdapterDevice.Calibrate(Hex("01 00 00 E1 84 7F 79 C0 23 08"), stickCenter, triggerRest);
            Assert.AreEqual(0x80, stickCenter[0]);
            Assert.AreEqual(0x84, stickCenter[1]);
            Assert.AreEqual(0, triggerRest[0]);
            Assert.AreEqual(0x23, triggerRest[1]);
        }
    }
}
