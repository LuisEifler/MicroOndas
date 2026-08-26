namespace MicroOndas.Models
{
    public sealed class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public sealed class ConfigureCredentialsRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public sealed class AuthenticationResult
    {
        public string Token { get; set; }
        public string Username { get; set; }
        public string ExpiresAtUtc { get; set; }
    }
}
