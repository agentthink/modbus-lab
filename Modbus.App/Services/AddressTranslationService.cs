namespace Modbus.App.Services
{
    /// <summary>
    /// Manages the conversion between the PLC (logical, 4xxxx) address and the PDU
    /// (0-based wire address) in ONE place. There is no "if address > 40000" logic
    /// scattered across the ViewModels.
    ///
    /// It subtracts the active profile base (e.g. 40000, so 40111 -> 111). If the user
    /// enters a small number (e.g. 111), it is accepted directly as a PDU address.
    /// </summary>
    public sealed class AddressTranslationService
    {
        /// <summary>Addressing base (set according to the active profile).</summary>
        public int Base { get; set; } = 40000;

        /// <summary>Does the entered address look logical (4xxxx)?</summary>
        public bool LooksLogical(int address) => address >= Base;

        /// <summary>Converts the entered address to a PDU. 40111 -> 111; 111 -> 111.</summary>
        public int ToPdu(int address) => address >= Base ? address - Base : address;

        /// <summary>Converts a PDU address to a logical address. 111 -> 40111.</summary>
        public int ToLogical(int pduAddress) => Base + pduAddress;
    }
}
