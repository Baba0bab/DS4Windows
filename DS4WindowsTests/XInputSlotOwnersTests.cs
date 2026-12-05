using System.Collections.Generic;
using DS4Windows;

namespace DS4WindowsTests
{
    [TestClass]
    public class XInputSlotOwnersTests
    {
        private static readonly List<VirtualXInputPad> NoPads = new List<VirtualXInputPad>();

        [TestMethod]
        public void EmptySlotHasNoOwner()
        {
            List<VirtualXInputPad> pads = new List<VirtualXInputPad>() { new VirtualXInputPad(0, 0, 0) };
            Assert.AreEqual(XInputSlotOwnerKind.Empty, XInputSlotOwners.Resolve(0, false, pads, out _));
        }

        [TestMethod]
        public void SlotOfAVirtualPadBelongsToDS4Windows()
        {
            List<VirtualXInputPad> pads = new List<VirtualXInputPad>()
            {
                new VirtualXInputPad(0, 0, 0, "DS4 v.2 [AA:BB]"),
                new VirtualXInputPad(2, 1, 1),
            };

            Assert.AreEqual(XInputSlotOwnerKind.DS4Windows, XInputSlotOwners.Resolve(2, true, pads, out VirtualXInputPad pad));
            Assert.AreEqual(1, pad.OutputSlot);
            Assert.AreEqual(1, pad.InputIndex);
        }

        [TestMethod]
        public void SlotWithoutVirtualPadBelongsToAnotherDevice()
        {
            List<VirtualXInputPad> pads = new List<VirtualXInputPad>() { new VirtualXInputPad(0, 0, 0) };
            Assert.AreEqual(XInputSlotOwnerKind.Other, XInputSlotOwners.Resolve(1, true, pads, out _));
            Assert.AreEqual(XInputSlotOwnerKind.Other, XInputSlotOwners.Resolve(1, true, NoPads, out _));
        }

        [TestMethod]
        public void UnknownVirtualSlotMakesOtherSlotsUncertain()
        {
            // Old ViGEmBus: the slot of the virtual pad is not reported
            List<VirtualXInputPad> pads = new List<VirtualXInputPad>()
            {
                new VirtualXInputPad(-1, 0, 0),
                new VirtualXInputPad(1, 1, 1),
            };

            Assert.AreEqual(XInputSlotOwnerKind.Unknown, XInputSlotOwners.Resolve(0, true, pads, out _));
            Assert.AreEqual(XInputSlotOwnerKind.DS4Windows, XInputSlotOwners.Resolve(1, true, pads, out _));
        }

        [TestMethod]
        public void CountsVirtualPadsPastTheFourthSlot()
        {
            List<VirtualXInputPad> pads = new List<VirtualXInputPad>()
            {
                new VirtualXInputPad(3, 0, 0),
                new VirtualXInputPad(4, 1, 1),
                new VirtualXInputPad(5, 2, 2),
                new VirtualXInputPad(-1, 3, 3),
            };

            Assert.AreEqual(2, XInputSlotOwners.CountBeyondXInput(pads));
            Assert.AreEqual(0, XInputSlotOwners.CountBeyondXInput(NoPads));
        }
    }
}
