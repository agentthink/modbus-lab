namespace Modbus.App.Models
{
    /// <summary>
    /// Definition of a single status/event bit. Profiles provide these; they are never
    /// hard-coded in a ViewModel. For a device with a status word, each bit maps to a name.
    /// </summary>
    public sealed class StatusBitDefinition
    {
        public int Bit { get; }
        public string Description { get; }
        public EventSeverity Severity { get; }

        public StatusBitDefinition(int bit, string description, EventSeverity severity)
        {
            Bit = bit;
            Description = description;
            Severity = severity;
        }
    }
}
