using System;

namespace Modbus.Communication.RTU
{
    /// <summary>
    /// Parity options used on a serial connection.
    /// Must match the setting in the target device's manual.
    /// </summary>
    public enum RtuParity
    {
        None,
        Odd,
        Even,
        Mark,
        Space
    }

    /// <summary>
    /// Stop bit options used on a serial connection.
    /// </summary>
    public enum RtuStopBits
    {
        One,
        OnePointFive,
        Two
    }

    /// <summary>
    /// Modbus RTU (COM / RS485 / serial port) connection settings.
    /// All of these values must match the target device's settings.
    /// </summary>
    public sealed class RtuConnectionSettings
    {
        /// <summary>Serial port name. Example: COM3.</summary>
        public string PortName { get; set; } = "COM3";

        /// <summary>Communication speed. Example: 9600 or 115200.</summary>
        public int BaudRate { get; set; } = 9600;

        /// <summary>Number of data bits per character. Usually 8 for Modbus RTU.</summary>
        public int DataBits { get; set; } = 8;

        /// <summary>Parity setting. Example: None (8N1) or Even (8E1).</summary>
        public RtuParity Parity { get; set; } = RtuParity.None;

        /// <summary>Stop bit setting. Usually One.</summary>
        public RtuStopBits StopBits { get; set; } = RtuStopBits.One;

        /// <summary>Read and write timeout, in milliseconds.</summary>
        public int Timeout { get; set; } = 3000;

        /// <summary>
        /// Validates the settings before the port is opened and produces a clear error.
        /// </summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(PortName))
                throw new ArgumentException("A COM port must be selected.", nameof(PortName));

            if (BaudRate <= 0)
                throw new ArgumentOutOfRangeException(nameof(BaudRate), "Baud rate must be greater than zero.");

            if (DataBits < 5 || DataBits > 8)
                throw new ArgumentOutOfRangeException(nameof(DataBits), "Data bits must be between 5 and 8.");

            if (Timeout < 100 || Timeout > 120_000)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Timeout),
                    "Timeout must be between 100 and 120000 ms.");
            }
        }

        /// <summary>Short representation, e.g. COM5, 9600, 8N1, 3000 ms.</summary>
        public string ToShortText()
        {
            string parityLetter = Parity switch
            {
                RtuParity.None => "N",
                RtuParity.Odd => "O",
                RtuParity.Even => "E",
                RtuParity.Mark => "M",
                RtuParity.Space => "S",
                _ => "?"
            };

            string stopText = StopBits switch
            {
                RtuStopBits.One => "1",
                RtuStopBits.OnePointFive => "1.5",
                RtuStopBits.Two => "2",
                _ => "?"
            };

            return $"{PortName}, {BaudRate}, {DataBits}{parityLetter}{stopText}, {Timeout} ms";
        }
    }
}
