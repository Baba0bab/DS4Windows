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
        public void OpenErrorDescriptionIsReadable()
        {
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(32), "another application");
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(5), "access denied");
            StringAssert.Contains(ConnectionHelpers.DescribeOpenError(1234), "1234");
        }
    }
}
