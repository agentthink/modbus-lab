using Modbus.Communication.Server;

using Xunit;

namespace Modbus.Tests
{
    public class ModbusRequestHandlerTests
    {
        private static ModbusRequestHandler NewHandler(out ModbusDataStore store)
        {
            store = new ModbusDataStore(256, 100);
            return new ModbusRequestHandler(store);
        }

        [Fact]
        public void Fc03_ReadsHoldingRegister()
        {
            ModbusRequestHandler handler = NewHandler(out ModbusDataStore store);
            store.SetHoldingRegister(10, 0x1234);

            // FC03, start 10, quantity 1
            byte[] response = handler.Process(new byte[] { 0x03, 0x00, 0x0A, 0x00, 0x01 });

            Assert.Equal(new byte[] { 0x03, 0x02, 0x12, 0x34 }, response);
        }

        [Fact]
        public void Fc06_WritesSingleRegister()
        {
            ModbusRequestHandler handler = NewHandler(out ModbusDataStore store);

            // FC06, address 20, value 0xABCD
            byte[] response = handler.Process(new byte[] { 0x06, 0x00, 0x14, 0xAB, 0xCD });

            Assert.Equal(new byte[] { 0x06, 0x00, 0x14, 0xAB, 0xCD }, response); // echo
            Assert.Equal(0xABCD, store.GetHoldingRegister(20));
        }

        [Fact]
        public void Fc15_WritesMultipleCoils()
        {
            ModbusRequestHandler handler = NewHandler(out ModbusDataStore store);

            // FC15, start 0, quantity 3, byteCount 1, coils 0b101 (coil0=1, coil1=0, coil2=1)
            byte[] response = handler.Process(new byte[] { 0x0F, 0x00, 0x00, 0x00, 0x03, 0x01, 0x05 });

            Assert.Equal(new byte[] { 0x0F, 0x00, 0x00, 0x00, 0x03 }, response);
            Assert.True(store.GetCoil(0));
            Assert.False(store.GetCoil(1));
            Assert.True(store.GetCoil(2));
        }

        [Fact]
        public void IllegalFunction_ReturnsException01()
        {
            ModbusRequestHandler handler = NewHandler(out _);

            byte[] response = handler.Process(new byte[] { 0x63, 0x00, 0x00 }); // 0x63 is undefined

            Assert.Equal(0x63 | 0x80, response[0]); // function with error bit set
            Assert.Equal(0x01, response[1]);        // Illegal Function
        }

        [Fact]
        public void OutOfRangeAddress_ReturnsException02()
        {
            ModbusRequestHandler handler = NewHandler(out _);

            // FC03 read starting far beyond the 256-register store
            byte[] response = handler.Process(new byte[] { 0x03, 0xFF, 0xF0, 0x00, 0x02 });

            Assert.Equal(0x03 | 0x80, response[0]);
            Assert.Equal(0x02, response[1]); // Illegal Data Address
        }
    }

    public class ModbusDataStoreTests
    {
        [Fact]
        public void SetHoldingRegister_RaisesChangedEvent()
        {
            var store = new ModbusDataStore(16, 16);
            int changedAddress = -1;
            ushort changedValue = 0;
            store.HoldingRegisterChanged += (a, v) => { changedAddress = a; changedValue = v; };

            store.SetHoldingRegister(5, 0x00FF);

            Assert.Equal(5, changedAddress);
            Assert.Equal(0x00FF, changedValue);
        }

        [Fact]
        public void SetSameValue_DoesNotRaiseEvent()
        {
            var store = new ModbusDataStore(16, 16);
            store.SetHoldingRegister(5, 42);

            bool raised = false;
            store.HoldingRegisterChanged += (_, _) => raised = true;
            store.SetHoldingRegister(5, 42); // same value

            Assert.False(raised);
        }
    }
}
