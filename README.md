# Modbus Communication Suite

[![CI](https://github.com/fratyaldiz/Modbus-Communication-Suite/actions/workflows/ci.yml/badge.svg)](https://github.com/fratyaldiz/Modbus-Communication-Suite/actions/workflows/ci.yml)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A general-purpose **Modbus** desktop tool that works as both a **Master (Client)** and a
**Slave (Server)** over **Modbus TCP** and **Modbus RTU** (serial / RS-485). It is built for
testing, simulating and debugging any Modbus device — PLCs, drives, sensors, meters, BMS
units, microcontroller boards — without needing the real hardware on the other end.

Written in **C# / .NET 9** with **WPF** and an **MVVM** architecture.

On launch the application shows a **role selection screen**; you pick **MASTER** or **SLAVE**
and only the working window for that role opens.

```
Launch → Role Selection
          ├── MASTER / CLIENT  → MasterWindow
          └── SLAVE  / SERVER  → SlaveWindow
```

For a TCP test you run two instances (one Slave, one Master). For an RTU test a single
instance acts as the RTU Master or RTU Slave, depending on the chosen role (the same COM
port cannot be opened by both sides at once).

## Features

**General**
- Role-based, separate Master / Slave windows (no mixed controls on one screen).
- Modbus **TCP** and **RTU**; function codes FC01, FC02, FC03, FC04, FC05, FC06, FC15, FC16.
- CRC verification, timeout handling and Modbus exception decoding.
- Byte-by-byte **Communication Traffic** view (HEX / DEC / BINARY + the meaning of each byte)
  and a professional, timestamped log.
- Settings are stored in `%LocalAppData%/ModbusCommunicationSuite/settings.json`
  (System.Text.Json, no extra dependencies).

**Master / Client**
- Connection setup (TCP: IP/Port, RTU: COM/Baud/Data/Parity/Stop/Timeout) with clear status
  text (Disconnected, Connecting, Connected, COM Port Open — Device Not Verified,
  Waiting Response, Device Responded, Timeout, CRC Error, Modbus Exception, Connection Error).
- Modbus request builder (Unit / Function / Address / Quantity / Write Value / FC16 Values)
  with **continuous polling** at a configurable scan rate.
- Register Watch, Bit Watch and a **Data Inspector**
  (Unsigned/Signed/Hex/Binary/UInt32/Int32/Float32/Double64, IEEE 754 aware) with a
  selectable **byte/word order** (AB CD / CD AB / BA DC / DC BA).
- Tx / Rx / Err / Timeout counters.
- Addresses are entered directly as the PLC address (e.g. `40001`); the PDU address is
  derived automatically.

**Slave / Server**
- **Dynamic register memory**: `+ Add Register`, `Edit`, `Delete`, `Clear Custom`.
- Define **any** device from scratch: holding/input registers, name, data type, scale, unit,
  description and writability. The tool is not tied to any specific device.
- **Save / Load register maps** to a JSON file, so a device definition can be stored and
  reused later (`Save Map` / `Load Map`).
- **Single source of truth**: the value shown in the UI and the Modbus server memory are
  synchronized both ways. Change a value on the Slave and the Master reads it instantly;
  when the Master writes with FC06/FC16 the Slave UI updates immediately.
- TCP (Listen Port) and RTU (COM/Baud/.../Unit ID) server.

## Architecture

| Layer | Responsibility |
|-------|----------------|
| `Modbus.Core` | Shared interfaces (`IModbusClient`) |
| `Modbus.Protocol` | Packet build/parse, CRC-16, function codes, data conversion (`DataConverter`, IEEE 754) |
| `Modbus.Communication` | TCP/RTU client + server, `ModbusDataStore`, `ModbusRequestHandler` |
| `Modbus.App` | WPF/MVVM: Views, ViewModels, Models, Profiles, Services |

`Modbus.App` internals:

```
Views/       RoleSelectionWindow, MasterWindow, SlaveWindow, AddEditRegisterWindow
ViewModels/  MasterViewModel, SlaveViewModel, AddEditRegisterViewModel, ViewModelBase
Models/      DeviceRegisterDefinition, BitItem, FrameByteItem, PacketFieldItem, ...
Profiles/    IDeviceProfile, EmptyDeviceProfile
Services/    RegisterMemoryService (single source of truth), AddressTranslationService,
             SettingsService, FrameAnalyzer
```

## Requirements

- .NET 9 SDK
- Windows (WPF)
- For RTU: a serial port or a USB-to-RS485/TTL adapter (optional)

## Build & Run

```bash
dotnet run --project Modbus.App/Modbus.App.csproj
```

Visual Studio: open `ModbusCommunicationSuite.slnx`, set `Modbus.App` as the startup project
and press F5.

## Usage

### TCP (two instances)

1. Run the app → **SLAVE / SERVER** → `+ Add Register` to define a few registers →
   Protocol `TCP` → Listen Port `1502` → **Start Server**.
2. Run the app a second time → **MASTER / CLIENT** → Protocol `TCP` → IP `127.0.0.1` →
   Port `1502` → **Connect**.
3. Master: Function `03 Read Holding Registers`, Address `40001`, Quantity `1` →
   **Send Request** → the value you set on the Slave is read back.

### Custom device

1. Slave → `+ Add Register`: PLC `40010`, Holding, Name `Temperature`, Raw `250`, Scale `0.1`,
   Unit `°C` → Save.
2. Master → FC03 Address `40010` Quantity `1` → raw `250`, which the Slave displays as
   `25.0 °C`.

### RTU (real hardware)

- If the board is a slave device: **Master** role, Protocol `RTU`, set the board's
  COM/baud/parity/Unit ID → Connect → Send/Poll.
- If the board is a master: **Slave** role, Protocol `RTU`, set COM/baud/Unit ID → Start Server.

## Supported Modbus functions

| Code | Operation |
|------|-----------|
| FC01 | Read Coils |
| FC02 | Read Discrete Inputs |
| FC03 | Read Holding Registers |
| FC04 | Read Input Registers |
| FC05 | Write Single Coil |
| FC06 | Write Single Register |
| FC15 | Write Multiple Coils |
| FC16 | Write Multiple Registers |

## Tests

Unit tests (xUnit) cover the protocol layer — CRC-16, packet building, response parsing,
IEEE 754 data conversion — and the Modbus request handler (FC03/FC06/FC15, exceptions).

```bash
dotnet test
```

CI runs the build and the full test suite on every push (see the badge above).

## License

Released under the MIT License. See [LICENSE](LICENSE).
