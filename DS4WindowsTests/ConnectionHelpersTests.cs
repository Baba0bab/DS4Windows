using System;
using DS4Windows;

namespace DS4WindowsTests
{
    [TestClass]
    public class ConnectionHelpersTests
    {
        [TestMethod]
        public void ParsesUsbHidPath()
        {
            Assert.IsTrue(ConnectionHelpers.TryParseVidPid(
                @"\\?\hid#vid_054c&pid_09cc#7&1f882a25&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}",
                out int vid, out int pid));
            Assert.AreEqual(0x054C, vid);
            Assert.AreEqual(0x09CC, pid);
        }

        [TestMethod]
        public void ParsesBluetoothHidPath()
        {
            Assert.IsTrue(ConnectionHelpers.TryParseVidPid(
                @"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_vid&0002054c_pid&09cc#9&61ebaa&2&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}",
                out int vid, out int pid));
            Assert.AreEqual(0x054C, vid);
            Assert.AreEqual(0x09CC, pid);
        }

        [TestMethod]
        public void ParsesBluetoothInstanceId()
        {
            Assert.IsTrue(ConnectionHelpers.TryParseVidPid(
                @"HID\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&09CC\9&61EBAA&2&0000",
                out int vid, out int pid));
            Assert.AreEqual(0x054C, vid);
            Assert.AreEqual(0x09CC, pid);
        }

        [TestMethod]
        public void RejectsVendorAssignedByBluetoothSig()
        {
            // 0001 is the Bluetooth SIG id source, so 0075 is not a USB vendor id
            Assert.IsFalse(ConnectionHelpers.TryParseVidPid(
                @"BTHENUM\{0000180F-0000-1000-8000-00805F9B34FB}_VID&00010075_PID&0100\8&8B124E8&1&80398C1E2B45_C00000000",
                out _, out _));
        }

        [TestMethod]
        public void RejectsTextWithoutIds()
        {
            Assert.IsFalse(ConnectionHelpers.TryParseVidPid(null, out _, out _));
            Assert.IsFalse(ConnectionHelpers.TryParseVidPid(string.Empty, out _, out _));
            Assert.IsFalse(ConnectionHelpers.TryParseVidPid(@"ROOT\SYSTEM\0001", out _, out _));
        }

        [TestMethod]
        public void ParsesBluetoothAddress()
        {
            Assert.IsTrue(ConnectionHelpers.TryParseBluetoothMac(
                @"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&09CC\8&8B124E8&1&A45385F30F76_C00000000",
                out string mac));
            Assert.AreEqual("A4:53:85:F3:0F:76", mac);
        }

        [TestMethod]
        public void RejectsInstanceIdWithoutAddress()
        {
            Assert.IsFalse(ConnectionHelpers.TryParseBluetoothMac(
                @"HID\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&09CC\9&61EBAA&2&0000",
                out _));
        }

        [TestMethod]
        public void RescanDelayGrowsThenStops()
        {
            Assert.AreEqual(TimeSpan.FromSeconds(5), ConnectionHelpers.NextRescanDelay(0));
            Assert.AreEqual(TimeSpan.FromSeconds(10), ConnectionHelpers.NextRescanDelay(1));
            Assert.AreEqual(TimeSpan.FromSeconds(20), ConnectionHelpers.NextRescanDelay(2));
            Assert.AreEqual(TimeSpan.FromSeconds(40), ConnectionHelpers.NextRescanDelay(3));
            Assert.AreEqual(TimeSpan.FromSeconds(80), ConnectionHelpers.NextRescanDelay(4));
            Assert.AreEqual(TimeSpan.FromSeconds(120), ConnectionHelpers.NextRescanDelay(5));
            Assert.AreEqual(TimeSpan.FromSeconds(120), ConnectionHelpers.NextRescanDelay(500));
            Assert.AreEqual(TimeSpan.FromSeconds(5), ConnectionHelpers.NextRescanDelay(-3));
        }

        [TestMethod]
        public void OnlyDisabledAndFailedStartAreRecoverable()
        {
            Assert.IsTrue(ConnectionHelpers.IsRecoverableProblem(22));
            Assert.IsTrue(ConnectionHelpers.IsRecoverableProblem(10));
            Assert.IsFalse(ConnectionHelpers.IsRecoverableProblem(0));
            Assert.IsFalse(ConnectionHelpers.IsRecoverableProblem(14));
            Assert.IsFalse(ConnectionHelpers.IsRecoverableProblem(28));
        }

        [TestMethod]
        public void ProblemDescriptionNamesTheCode()
        {
            StringAssert.Contains(ConnectionHelpers.DescribeProblem(22), "disabled");
            StringAssert.Contains(ConnectionHelpers.DescribeProblem(22), "22");
            StringAssert.Contains(ConnectionHelpers.DescribeProblem(999), "999");
        }

        [TestMethod]
        public void OpenErrorDescriptionIsReadable()
        {
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(32), "another application");
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(5), "access denied");
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(1234), "1234");
        }

        [TestMethod]
        public void UnknownBluetoothAddressIsNotConnected()
        {
            // No radio, or no such device: must answer false without throwing
            Assert.IsFalse(ConnectionHelpers.IsBluetoothDeviceConnected("00:00:00:00:00:01"));
            Assert.IsFalse(ConnectionHelpers.IsBluetoothDeviceConnected(null));
            Assert.IsFalse(ConnectionHelpers.IsBluetoothDeviceConnected("not a mac"));
        }
    }
}
