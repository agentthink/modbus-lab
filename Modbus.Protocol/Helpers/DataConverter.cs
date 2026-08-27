using System;
using System.Globalization;
using System.Text;

namespace Modbus.Protocol.Helpers
{
    /// <summary>
    /// Modbus registers are 16-bit boxes. To carry a 32- or 64-bit number (Long / Float /
    /// Double), several registers are placed side by side.
    ///
    /// But which register comes first, and which byte of each register comes first? There is
    /// NO single standard for this; it depends on the device manufacturer. That is why Modbus
    /// tools show all 4 possibilities at once.
    ///
    /// Naming: the raw bytes of the registers are called A, B, C, D... in order.
    ///   Register0 = [A][B]     Register1 = [C][D]
    ///
    ///   ABCD : no change. (Big-Endian / "high word first")
    ///   CDAB : reverse the words (registers).
    ///   BADC : reverse the two bytes WITHIN each word.
    ///   DCBA : reverse everything. (Little-Endian)
    ///
    /// The same rule applies for 64-bit; only the name gets longer:
    ///   AB CD EF GH / GH EF CD AB / BA DC FE HG / HG FE DC BA
    /// </summary>
    public enum RegisterByteOrder
    {
        ABCD = 0,
        CDAB = 1,
        BADC = 2,
        DCBA = 3
    }

    /// <summary>
    /// Converts raw register values into human-readable data types and explains the bit
    /// structure of IEEE 754 floating-point numbers.
    /// </summary>
    public static class DataConverter
    {
        /// <summary>Byte-order options shown in the UI (for 32-bit).</summary>
        public static readonly string[] ByteOrderNames32 = { "AB CD", "CD AB", "BA DC", "DC BA" };

        /// <summary>Byte-order options shown in the UI (for 64-bit).</summary>
        public static readonly string[] ByteOrderNames64 =
        {
            "AB CD EF GH", "GH EF CD AB", "BA DC FE HG", "HG FE DC BA"
        };

        /// <summary>Parses a text like "AB CD" into the enum. Anything unknown is treated as ABCD.</summary>
        public static RegisterByteOrder ParseByteOrder(string? text)
        {
            string key = (text ?? string.Empty).Replace(" ", string.Empty).ToUpperInvariant();

            return key switch
            {
                "ABCD" or "ABCDEFGH" => RegisterByteOrder.ABCD,
                "CDAB" or "GHEFCDAB" => RegisterByteOrder.CDAB,
                "BADC" or "BADCFEHG" => RegisterByteOrder.BADC,
                "DCBA" or "HGFEDCBA" => RegisterByteOrder.DCBA,
                _ => RegisterByteOrder.ABCD
            };
        }

        // ================================================================
        // STEP 1: convert the register array into a byte array
        // ================================================================

        /// <summary>
        /// Expands each register into 2 bytes the way Modbus expects (high byte first).
        /// Example: [0x1234, 0xABCD] -> [0x12, 0x34, 0xAB, 0xCD]
        /// </summary>
        public static byte[] ToBigEndianBytes(ushort[] registers)
        {
            if (registers == null)
                return Array.Empty<byte>();

            byte[] bytes = new byte[registers.Length * 2];

            for (int i = 0; i < registers.Length; i++)
            {
                bytes[(i * 2)] = (byte)(registers[i] >> 8);   // high byte
                bytes[(i * 2) + 1] = (byte)(registers[i] & 0xFF); // low byte
            }

            return bytes;
        }

        /// <summary>
        /// Reorders the bytes according to the selected order.
        /// The result is ALWAYS interpreted as "most-significant byte first" (big-endian).
        /// </summary>
        public static byte[] Reorder(ushort[] registers, RegisterByteOrder order)
        {
            byte[] bytes = ToBigEndianBytes(registers);

            return order switch
            {
                RegisterByteOrder.ABCD => bytes,
                RegisterByteOrder.CDAB => SwapWords(bytes),
                RegisterByteOrder.BADC => SwapBytesInsideWords(bytes),
                RegisterByteOrder.DCBA => ReverseAll(bytes),
                _ => bytes
            };
        }

        /// <summary>Reverses the register (word) order: [AB][CD] -> [CD][AB]</summary>
        private static byte[] SwapWords(byte[] bytes)
        {
            byte[] result = new byte[bytes.Length];
            int wordCount = bytes.Length / 2;

            for (int i = 0; i < wordCount; i++)
            {
                int source = (wordCount - 1 - i) * 2;
                result[i * 2] = bytes[source];
                result[(i * 2) + 1] = bytes[source + 1];
            }

            return result;
        }

        /// <summary>Swaps the two bytes inside each word: [AB] -> [BA]</summary>
        private static byte[] SwapBytesInsideWords(byte[] bytes)
        {
            byte[] result = new byte[bytes.Length];

            for (int i = 0; i < bytes.Length; i += 2)
            {
                result[i] = bytes[i + 1];
                result[i + 1] = bytes[i];
            }

            return result;
        }

        /// <summary>Reverses the entire byte array from start to end.</summary>
        private static byte[] ReverseAll(byte[] bytes)
        {
            byte[] result = (byte[])bytes.Clone();
            Array.Reverse(result);
            return result;
        }

        /// <summary>
        /// BitConverter uses this machine's native byte order (Intel/AMD = little-endian).
        /// Our array is big-endian, so we reverse it when needed.
        /// </summary>
        private static byte[] ToMachineOrder(byte[] bigEndian)
        {
            if (!BitConverter.IsLittleEndian)
                return bigEndian;

            byte[] copy = (byte[])bigEndian.Clone();
            Array.Reverse(copy);
            return copy;
        }

        // ================================================================
        // STEP 2: convert to a number
        // ================================================================

        public static ushort ToUInt16(ushort register) => register;

        public static short ToInt16(ushort register) => unchecked((short)register);

        public static uint ToUInt32(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToUInt32(b, 0);
        }

        public static int ToInt32(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToInt32(b, 0);
        }

        public static float ToFloat32(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToSingle(b, 0);
        }

        public static ulong ToUInt64(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToUInt64(b, 0);
        }

        public static long ToInt64(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToInt64(b, 0);
        }

        public static double ToDouble64(ushort[] registers, RegisterByteOrder order)
        {
            byte[] b = ToMachineOrder(Reorder(registers, order));
            return BitConverter.ToDouble(b, 0);
        }

        /// <summary>
        /// Reads the registers as ASCII text. Non-printable characters become dots.
        /// </summary>
        public static string ToAscii(ushort[] registers, RegisterByteOrder order)
        {
            byte[] bytes = Reorder(registers, order);
            StringBuilder text = new(bytes.Length);

            foreach (byte value in bytes)
                text.Append(value >= 32 && value <= 126 ? (char)value : '.');

            return text.ToString();
        }

        // ================================================================
        // STEP 3: display helpers
        // ================================================================

        /// <summary>Produces a hex text such as 0x1234.</summary>
        public static string ToHex(ushort register) => $"0x{register:X4}";

        /// <summary>Writes a byte array in the form "12 34 AB CD".</summary>
        public static string ToHex(byte[] bytes) =>
            bytes.Length == 0 ? "(empty)" : BitConverter.ToString(bytes).Replace("-", " ");

        /// <summary>Writes a 16-bit value in the form "0000 0000 0000 0000".</summary>
        public static string ToBinary(ushort register)
        {
            string bits = Convert.ToString(register, 2).PadLeft(16, '0');
            return GroupInFours(bits);
        }

        /// <summary>Writes a single byte in the form "0000 0000".</summary>
        public static string ToBinary(byte value)
        {
            string bits = Convert.ToString(value, 2).PadLeft(8, '0');
            return GroupInFours(bits);
        }

        /// <summary>Groups the bits in fours to make them easier to read.</summary>
        public static string GroupInFours(string bits)
        {
            StringBuilder result = new(bits.Length + (bits.Length / 4));

            for (int i = 0; i < bits.Length; i++)
            {
                if (i > 0 && i % 4 == 0)
                    result.Append(' ');

                result.Append(bits[i]);
            }

            return result.ToString();
        }

        /// <summary>Writes a float value in a short scientific form, as in typical emulators.</summary>
        public static string Format(float value)
        {
            if (float.IsNaN(value)) return "NaN";
            if (float.IsPositiveInfinity(value)) return "+Infinity";
            if (float.IsNegativeInfinity(value)) return "-Infinity";

            return value.ToString("G7", CultureInfo.InvariantCulture);
        }

        /// <summary>Writes a double value.</summary>
        public static string Format(double value)
        {
            if (double.IsNaN(value)) return "NaN";
            if (double.IsPositiveInfinity(value)) return "+Infinity";
            if (double.IsNegativeInfinity(value)) return "-Infinity";

            return value.ToString("G15", CultureInfo.InvariantCulture);
        }

        // ================================================================
        // STEP 4: IEEE 754 bit analysis
        // ================================================================

        /// <summary>
        /// Breaks a 32-bit (single precision) IEEE 754 number into its parts.
        /// Bit layout: [1 sign bit][8 exponent bits][23 mantissa bits]
        /// </summary>
        public static Ieee754Analysis AnalyzeSingle(ushort[] registers, RegisterByteOrder order)
        {
            byte[] bigEndian = Reorder(registers, order);
            uint bits = 0;

            for (int i = 0; i < 4 && i < bigEndian.Length; i++)
                bits = (bits << 8) | bigEndian[i];

            int sign = (int)(bits >> 31);
            int rawExponent = (int)((bits >> 23) & 0xFF);
            uint mantissa = bits & 0x7FFFFF;

            return Build(
                formatName: "Single (32 bit) — 1 sign + 8 exponent + 23 mantissa",
                fullBits: Convert.ToString(bits, 2).PadLeft(32, '0'),
                hex: $"0x{bits:X8}",
                sign: sign,
                rawExponent: rawExponent,
                exponentBitCount: 8,
                maxExponent: 0xFF,
                bias: 127,
                mantissaBits: Convert.ToString(mantissa, 2).PadLeft(23, '0'),
                mantissaRaw: mantissa,
                mantissaDivisor: 8388608.0, // 2^23
                value: Format(ToFloat32(registers, order)));
        }

        /// <summary>
        /// Breaks a 64-bit (double precision) IEEE 754 number into its parts.
        /// Bit layout: [1 sign bit][11 exponent bits][52 mantissa bits]
        /// </summary>
        public static Ieee754Analysis AnalyzeDouble(ushort[] registers, RegisterByteOrder order)
        {
            byte[] bigEndian = Reorder(registers, order);
            ulong bits = 0;

            for (int i = 0; i < 8 && i < bigEndian.Length; i++)
                bits = (bits << 8) | bigEndian[i];

            int sign = (int)(bits >> 63);
            int rawExponent = (int)((bits >> 52) & 0x7FF);
            ulong mantissa = bits & 0xFFFFFFFFFFFFF;

            return Build(
                formatName: "Double (64 bit) — 1 sign + 11 exponent + 52 mantissa",
                fullBits: Convert.ToString((long)bits, 2).PadLeft(64, '0'),
                hex: $"0x{bits:X16}",
                sign: sign,
                rawExponent: rawExponent,
                exponentBitCount: 11,
                maxExponent: 0x7FF,
                bias: 1023,
                mantissaBits: Convert.ToString((long)mantissa, 2).PadLeft(52, '0'),
                mantissaRaw: mantissa,
                mantissaDivisor: 4503599627370496.0, // 2^52
                value: Format(ToDouble64(registers, order)));
        }

        private static Ieee754Analysis Build(
            string formatName,
            string fullBits,
            string hex,
            int sign,
            int rawExponent,
            int exponentBitCount,
            int maxExponent,
            int bias,
            string mantissaBits,
            ulong mantissaRaw,
            double mantissaDivisor,
            string value)
        {
            // Determine which class the number falls into.
            string category;
            bool hasHiddenOne;
            int actualExponent;

            if (rawExponent == 0 && mantissaRaw == 0)
            {
                category = "Zero (all exponent and mantissa bits 0)";
                hasHiddenOne = false;
                actualExponent = 1 - bias;
            }
            else if (rawExponent == 0)
            {
                category = "Denormal / subnormal (exponent 0, no hidden 1 — a very small number)";
                hasHiddenOne = false;
                actualExponent = 1 - bias;
            }
            else if (rawExponent == maxExponent && mantissaRaw == 0)
            {
                category = "Infinity (exponent bits all 1, mantissa 0)";
                hasHiddenOne = false;
                actualExponent = 0;
            }
            else if (rawExponent == maxExponent)
            {
                category = "NaN — not a number (exponent bits all 1, mantissa not 0)";
                hasHiddenOne = false;
                actualExponent = 0;
            }
            else
            {
                category = "Normal number (has a hidden 1)";
                hasHiddenOne = true;
                actualExponent = rawExponent - bias;
            }

            double fraction = (hasHiddenOne ? 1.0 : 0.0) + (mantissaRaw / mantissaDivisor);

            string formula = rawExponent == maxExponent
                ? "Special value — the normal formula does not apply."
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "(-1)^{0} x {1} x 2^({2}) = {3}",
                    sign,
                    fraction.ToString("G10", CultureInfo.InvariantCulture),
                    actualExponent,
                    value);

            return new Ieee754Analysis
            {
                FormatName = formatName,
                SignBit = sign.ToString(),
                SignMeaning = sign == 0 ? "Positive (+)" : "Negative (-)",
                ExponentBits = GroupInFours(fullBits.Substring(1, exponentBitCount)),
                RawExponent = rawExponent,
                Bias = bias,
                ActualExponent = actualExponent,
                MantissaBits = GroupInFours(mantissaBits),
                MantissaFraction = fraction.ToString("G10", CultureInfo.InvariantCulture),
                Category = category,
                Formula = formula,
                FullBinary = GroupInFours(fullBits),
                Hex = hex,
                Value = value
            };
        }
    }

    /// <summary>A bit-by-bit explanation of an IEEE 754 number.</summary>
    public sealed class Ieee754Analysis
    {
        public string FormatName { get; init; } = string.Empty;
        public string SignBit { get; init; } = string.Empty;
        public string SignMeaning { get; init; } = string.Empty;
        public string ExponentBits { get; init; } = string.Empty;
        public int RawExponent { get; init; }
        public int Bias { get; init; }
        public int ActualExponent { get; init; }
        public string MantissaBits { get; init; } = string.Empty;
        public string MantissaFraction { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Formula { get; init; } = string.Empty;
        public string FullBinary { get; init; } = string.Empty;
        public string Hex { get; init; } = string.Empty;
        public string Value { get; init; } = string.Empty;
    }
}
