using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;

using Modbus.Communication.RTU;
using Modbus.Protocol.Builders;
using Modbus.Protocol.Helpers;

namespace Modbus.Communication.Server
{
    /// <summary>
    /// Modbus RTU SLAVE (a server / virtual device over a serial port).
    ///
    /// WHEN? When the other device is a Modbus MASTER (it asks the questions), this
    /// application must act as a SLAVE and answer. This class opens a COM port, listens
    /// for incoming RTU requests, verifies the CRC and produces the response.
    /// (When the other device is a SLAVE, use the ModbusRtuClient / Master side instead.)
    ///
    /// The request-processing logic lives in ModbusRequestHandler; this class only does
    /// serial read/write and RTU framing (CRC). The DataStore is SHARED with the TCP
    /// server, so the values in the UI table apply here as well.
    /// </summary>
    public sealed class ModbusRtuServer
    {
        private readonly RtuConnectionSettings _settings;
        private readonly ModbusDataStore _dataStore;
        private byte _unitId;
        private readonly ModbusRequestHandler _handler;
        private readonly PacketBuilder _builder = new();

        private SerialPort? _port;
        private CancellationTokenSource? _cts;

        public event Action<string>? OnLog;
        public bool IsRunning { get; private set; }

        /// <param name="unitId">Address of this virtual device. The Master queries this address (1-247).</param>
        public ModbusRtuServer(ModbusDataStore dataStore, RtuConnectionSettings settings, byte unitId = 1)
        {
            if (dataStore == null) throw new ArgumentNullException(nameof(dataStore));
            _dataStore = dataStore;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _unitId = unitId;
            _handler = new ModbusRequestHandler(dataStore, Log);
        }

        public void Start()
        {
            if (IsRunning) return;

            _settings.Validate();

            _port = new SerialPort
            {
                PortName = _settings.PortName.Trim(),
                BaudRate = _settings.BaudRate,
                DataBits = _settings.DataBits,
                Parity = MapParity(_settings.Parity),
                StopBits = MapStopBits(_settings.StopBits),
                Handshake = Handshake.None,
                ReadTimeout = 50,
                WriteTimeout = _settings.Timeout
            };

            _port.Open();
            _port.DiscardInBuffer();
            _port.DiscardOutBuffer();

            _cts = new CancellationTokenSource();
            IsRunning = true;
            Log($"RTU Slave started. Listening on {_settings.PortName} @ {_settings.BaudRate}, Unit {_unitId}.");

            _ = Task.Run(() => ListenLoop(_cts.Token));
        }

        public void Stop()
        {
            if (!IsRunning) return;

            IsRunning = false;
            _cts?.Cancel();

            try
            {
                if (_port != null && _port.IsOpen)
                    _port.Close();
            }
            catch { /* a close error is harmless */ }
            finally
            {
                _port?.Dispose();
                _port = null;
            }

            Log("RTU Slave stopped.");
        }

        private void ListenLoop(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested && _port != null && _port.IsOpen)
                {
                    byte[] frame = ReadFrame(_port, token);
                    if (frame.Length == 0) continue; // no data, keep listening

                    if (frame.Length < 4)
                    {
                        Log("[RTU Slave] Skipped a too-short frame: " + ToHex(frame));
                        continue;
                    }

                    if (!CheckCrc(frame))
                    {
                        Log("[RTU Slave] CRC error, frame skipped: " + ToHex(frame));
                        continue;
                    }

                    byte slaveId = frame[0];

                    // Only handle requests addressed to us (or the broadcast address 0).
                    if (slaveId != _unitId && slaveId != 0)
                        continue;

                    Log("[RTU Slave RX] " + ToHex(frame));

                    // PDU = the frame without the Slave ID (front) and the CRC (last 2 bytes).
                    byte[] pdu = new byte[frame.Length - 3];
                    Array.Copy(frame, 1, pdu, 0, pdu.Length);

                    byte[] responsePdu = _handler.Process(pdu);

                    // Broadcast (0) requests are not answered.
                    if (slaveId == 0) continue;

                    byte[] response = _builder.WrapRtu(slaveId, responsePdu);
                    _port.Write(response, 0, response.Length);
                    Log("[RTU Slave TX] " + ToHex(response));
                }
            }
            catch (OperationCanceledException) { /* normal stop */ }
            catch (Exception ex)
            {
                Log("RTU Slave listen error: " + ex.Message);
            }
        }

        /// <summary>
        /// Reads one complete RTU frame. In RTU the packet length is not in a header; packets
        /// are separated by the SILENCE (idle gap) between them. After the first byte arrives,
        /// if no new byte comes for a short time we consider the frame complete.
        /// </summary>
        private static byte[] ReadFrame(SerialPort port, CancellationToken token)
        {
            List<byte> buffer = new(256);

            // 1) Wait for the first byte (otherwise TimeoutException; retried in the loop).
            try
            {
                buffer.Add((byte)port.ReadByte());
            }
            catch (TimeoutException)
            {
                return Array.Empty<byte>();
            }

            // 2) Keep reading while bytes keep flowing; stop on a short gap.
            while (!token.IsCancellationRequested)
            {
                try
                {
                    buffer.Add((byte)port.ReadByte());
                }
                catch (TimeoutException)
                {
                    break; // silence = frame complete
                }
            }

            return buffer.ToArray();
        }

        private static bool CheckCrc(byte[] frame)
        {
            int len = frame.Length;
            byte[] withoutCrc = new byte[len - 2];
            Array.Copy(frame, 0, withoutCrc, 0, len - 2);

            ushort calc = CRC16.Calculate(withoutCrc);
            byte calcLo = (byte)(calc & 0xFF);
            byte calcHi = (byte)(calc >> 8);

            // In RTU the CRC is sent "low byte first, then high byte".
            return frame[len - 2] == calcLo && frame[len - 1] == calcHi;
        }

        private static Parity MapParity(RtuParity parity) => parity switch
        {
            RtuParity.None => Parity.None,
            RtuParity.Odd => Parity.Odd,
            RtuParity.Even => Parity.Even,
            RtuParity.Mark => Parity.Mark,
            RtuParity.Space => Parity.Space,
            _ => Parity.None
        };

        private static StopBits MapStopBits(RtuStopBits stopBits) => stopBits switch
        {
            RtuStopBits.One => StopBits.One,
            RtuStopBits.OnePointFive => StopBits.OnePointFive,
            RtuStopBits.Two => StopBits.Two,
            _ => StopBits.One
        };

        private static string ToHex(byte[] data) => BitConverter.ToString(data).Replace("-", " ");

        private void Log(string message) => OnLog?.Invoke(message);
    }
}
