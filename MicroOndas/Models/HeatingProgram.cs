namespace MicroOndas.Models
{
    public sealed class HeatingProgram
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Food { get; set; }
        public int TimeSeconds { get; set; }
        public int Power { get; set; }
        public string HeatingCharacter { get; set; }
        public string Instructions { get; set; }
        public bool IsCustom { get; set; }
    }
}
