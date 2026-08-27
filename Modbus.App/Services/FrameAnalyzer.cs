using System.Collections.ObjectModel;

using Modbus.App.Models;
using Modbus.Protocol.Helpers;

namespace Modbus.App.Services
{
    /// <summary>
    /// Analyzes a Modbus frame byte by byte (for the Communication Traffic panel).
    /// For each byte it produces the HEX/DEC/BINARY representation and the MEANING in the
    /// protocol. Used by both the Master (TX=request, RX=response) and the Slave
    /// (RX=request, TX=response).
    /// </summary>
    public static class FrameAnalyzer
    {
        public static void Fill(ObservableCollection<FrameByteItem> target, byte[] frame, bool isTcp, bool isResponse)
        {
            target.Clear();
            if (frame == null) return;

            for (int i = 0; i < frame.Length; i++)
            {
                target.Add(new FrameByteItem
                {
                    Offset = i,
                    Hex = $"0x{frame[i]:X2}",
                    Decimal = frame[i],
                    Binary = DataConverter.ToBinary(frame[i]),
                    Meaning = Describe(i, frame, isTcp, isResponse)
                });
            }
        }

        private static string Describe(int index, byte[] frame, bool isTcp, bool isResponse)
        {
            if (isTcp)
            {
                switch (index)
                {
                    case 0: return "MBAP — Transaction ID (high byte)";
                    case 1: return "MBAP — Transaction ID (low byte)";
                    case 2: return "MBAP — Protocol ID (high byte), 0 for Modbus";
                    case 3: return "MBAP — Protocol ID (low byte), 0 for Modbus";
                    case 4: return "MBAP — Length (high byte)";
                    case 5: return "MBAP — Length (low byte), number of following bytes";
                    case 6: return "MBAP — Unit ID (target device)";
                    case 7: return "PDU — Function Code";
                }
                return DescribePdu(index - 8, frame.Length > 7 ? frame[7] : (byte)0, isResponse);
            }

            // RTU: [Slave ID][Function][Data...][CRC Low][CRC High]
            if (index == 0) return "RTU — Slave ID (target device address)";
            if (index == 1) return "PDU — Function Code";
            if (index == frame.Length - 2) return "RTU — CRC (low byte)";
            if (index == frame.Length - 1) return "RTU — CRC (high byte)";
            return DescribePdu(index - 2, frame.Length > 1 ? frame[1] : (byte)0, isResponse);
        }

        private static string DescribePdu(int dataIndex, byte functionCode, bool isResponse)
        {
            if ((functionCode & 0x80) != 0)
                return dataIndex == 0 ? "Exception Code (error reason)" : "Error response data";

            if (!isResponse)
            {
                if (functionCode == 0x10)
                {
                    return dataIndex switch
                    {
                        0 => "Request — Start address (high byte)",
                        1 => "Request — Start address (low byte)",
                        2 => "Request — Register count to write (high byte)",
                        3 => "Request — Register count to write (low byte)",
                        4 => "Request — Byte Count (count × 2)",
                        _ => $"Request — Register {(dataIndex - 5) / 2} ({(((dataIndex - 5) % 2 == 0) ? "high" : "low")} byte)"
                    };
                }

                if (functionCode == 0x0F)
                {
                    return dataIndex switch
                    {
                        0 => "Request — Start address (high byte)",
                        1 => "Request — Start address (low byte)",
                        2 => "Request — Coil count (high byte)",
                        3 => "Request — Coil count (low byte)",
                        4 => "Request — Byte Count",
                        _ => $"Request — Packed coil data (byte {dataIndex - 5})"
                    };
                }

                bool isSingleWrite = functionCode == 0x05 || functionCode == 0x06;
                return dataIndex switch
                {
                    0 => "Request — Start Address (high byte)",
                    1 => "Request — Start Address (low byte)",
                    2 => isSingleWrite
                        ? (functionCode == 0x05 ? "Request — Coil value (high byte: FF=ON, 00=OFF)" : "Request — Value to write (high byte)")
                        : "Request — Quantity (high byte)",
                    3 => isSingleWrite
                        ? (functionCode == 0x05 ? "Request — Coil value (low byte, always 00)" : "Request — Value to write (low byte)")
                        : "Request — Quantity (low byte)",
                    _ => "Request data"
                };
            }

            if (functionCode == 0x05 || functionCode == 0x06 || functionCode == 0x0F || functionCode == 0x10)
            {
                return dataIndex switch
                {
                    0 => "Response — Address/start (high byte)",
                    1 => "Response — Address/start (low byte)",
                    2 => "Response — Value/count (high byte)",
                    3 => "Response — Value/count (low byte)",
                    _ => "Response data"
                };
            }

            if (dataIndex == 0) return "Response — Byte Count (how many data bytes follow)";

            if (functionCode == 0x01 || functionCode == 0x02)
                return $"Response — Packed bit data (byte {dataIndex - 1})";

            int registerIndex = (dataIndex - 1) / 2;
            bool isHighByte = (dataIndex - 1) % 2 == 0;
            return $"Response — Register {registerIndex} ({(isHighByte ? "high" : "low")} byte)";
        }
    }
}
