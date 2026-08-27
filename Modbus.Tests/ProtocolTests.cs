using Modbus.Protocol.Builders;
using Modbus.Protocol.Functions;
using Modbus.Protocol.Helpers;
using Modbus.Protocol.Parsers;
using Modbus.Protocol.Packets;

using Xunit;

namespace Modbus.Tests
{
    public class PacketBuilderTests
    {
        private readonly PacketBuilder _builder = new();

        [Fact]
        public void BuildReadPdu_Fc03_HasExpectedBytes()
        {
            byte[] pdu = _builder.BuildReadPdu(ModbusFunctionCode.ReadHoldingRegisters, 100, 2);
            Assert.Equal(new byte[] { 0x03, 0x00, 0x64, 0x00, 0x02 }, pdu);
        }

        [Fact]
        public void BuildWriteMultipleCoilsPdu_PacksBitsLowFirst()
        {
            // coils 0 and 2 set, coil 1 clear -> byte 0b0000_0101 = 0x05
            byte[] pdu = _builder.BuildWriteMultipleCoilsPdu(0, new[] { true, false, true });
            Assert.Equal(new byte[] { 0x0F, 0x00, 0x00, 0x00, 0x03, 0x01, 0x05 }, pdu);
        }

        [Fact]
        public void WrapRtu_AppendsValidCrc_RoundTripsThroughParser()
        {
            byte[] pdu = { 0x03, 0x02, 0x12, 0x34 }; // FC03 response: 1 register = 0x1234
            byte[] frame = _builder.WrapRtu(1, pdu);

            ModbusPacket packet = new ResponseParser().ParseRtuResponse(frame); // throws on bad CRC
            Assert.Equal(1, packet.SlaveId);
            Assert.Equal(0x03, packet.FunctionCode);

            ushort[] values = new ResponseParser().ReadRegisterValues(packet);
            Assert.Equal(new ushort[] { 0x1234 }, values);
        }
    }

    public class Crc16Tests
    {
        [Fact]
        public void TamperedFrame_FailsCrcCheck()
        {
            var builder = new PacketBuilder();
            byte[] frame = builder.WrapRtu(1, new byte[] { 0x03, 0x02, 0x12, 0x34 });

            frame[2] ^= 0xFF; // corrupt a payload byte

            Assert.ThrowsAny<System.Exception>(() => new ResponseParser().ParseRtuResponse(frame));
        }

        [Fact]
        public void Calculate_IsDeterministic()
        {
            byte[] data = { 0x01, 0x03, 0x00, 0x00, 0x00, 0x01 };
            Assert.Equal(CRC16.Calculate(data), CRC16.Calculate(data));
        }
    }

    public class DataConverterTests
    {
        [Fact]
        public void ToUInt32_Abcd_IsBigEndian()
        {
            uint value = DataConverter.ToUInt32(new ushort[] { 0x1234, 0x5678 }, RegisterByteOrder.ABCD);
            Assert.Equal(0x12345678u, value);
        }

        [Fact]
        public void ToUInt32_Cdab_SwapsWords()
        {
            uint value = DataConverter.ToUInt32(new ushort[] { 0x1234, 0x5678 }, RegisterByteOrder.CDAB);
            Assert.Equal(0x56781234u, value);
        }

        [Fact]
        public void ToInt16_InterpretsSign()
        {
            Assert.Equal((short)-1, DataConverter.ToInt16(0xFFFF));
        }

        [Fact]
        public void ToFloat32_DecodesIeee754()
        {
            // 0x42F6E979 = 123.456f
            float value = DataConverter.ToFloat32(new ushort[] { 0x42F6, 0xE979 }, RegisterByteOrder.ABCD);
            Assert.Equal(123.456f, value, 3);
        }

        [Fact]
        public void ParseByteOrder_MapsText()
        {
            Assert.Equal(RegisterByteOrder.CDAB, DataConverter.ParseByteOrder("CD AB"));
            Assert.Equal(RegisterByteOrder.ABCD, DataConverter.ParseByteOrder("unknown"));
        }
    }

    public class ResponseParserTests
    {
        [Fact]
        public void ReadRegisterValues_ParsesTwoRegisters()
        {
            var packet = new ModbusPacket
            {
                FunctionCode = 0x03,
                Data = new byte[] { 0x04, 0x00, 0x0A, 0x00, 0x14 } // byteCount 4, regs 10 and 20
            };

            ushort[] values = new ResponseParser().ReadRegisterValues(packet);
            Assert.Equal(new ushort[] { 10, 20 }, values);
        }

        [Fact]
        public void IsErrorResponse_DetectsExceptionBit()
        {
            var normal = new ModbusPacket { FunctionCode = 0x03 };
            var error = new ModbusPacket { FunctionCode = 0x83 };

            var parser = new ResponseParser();
            Assert.False(parser.IsErrorResponse(normal));
            Assert.True(parser.IsErrorResponse(error));
        }
    }
}
