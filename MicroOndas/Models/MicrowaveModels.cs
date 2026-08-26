namespace MicroOndas.Models
{
    public enum MicrowaveState
    {
        Stopped,
        Heating,
        Paused,
        Completed
    }

    public sealed class HeatingRequest
    {
        public int? TimeSeconds { get; set; }
        public int? Power { get; set; }
        public string ProgramId { get; set; }
    }

    public sealed class MicrowaveSnapshot
    {
        public MicrowaveState State { get; set; }
        public int RemainingSeconds { get; set; }
        public int TotalSeconds { get; set; }
        public int Power { get; set; }
        public string HeatingCharacter { get; set; }
        public string HeatingString { get; set; }
        public string ProgramId { get; set; }
        public string ProgramName { get; set; }
        public bool IsProgram { get; set; }
        public bool CanAddTime { get; set; }
    }
}
