using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using MicroOndas.Models;
using Newtonsoft.Json;

namespace MicroOndas.Services
{
    /// <summary>
    /// Gerencia as credenciais da aplicação e os tokens de autenticação mantidos em memória.
    /// </summary>
    public sealed class AuthenticationService
    {
        private readonly string _credentialFile;
        private readonly TimeSpan _tokenLifetime;
        private readonly IDictionary<string, TokenRecord> _tokens =
            new Dictionary<string, TokenRecord>(StringComparer.Ordinal);
        private readonly object _sync = new object();

        /// <summary>
        /// Inicializa o serviço com o arquivo de credenciais e o tempo de validade dos tokens.
        /// </summary>
        public AuthenticationService(string credentialFile, TimeSpan tokenLifetime)
        {
            _credentialFile = credentialFile;
            _tokenLifetime = tokenLifetime;
        }

        /// <summary>
        /// Verifica se as credenciais de acesso já foram configuradas e persistidas.
        /// </summary>
        public bool HasCredentials()
        {
            lock (_sync)
            {
                return File.Exists(_credentialFile);
            }
        }

        /// <summary>
        /// Valida e grava uma nova credencial usando salt e hash SHA-256, invalidando tokens anteriores.
        /// </summary>
        public void Configure(string username, string password)
        {
            ValidateCredentials(username, password);

            var salt = RandomBytes(32);
            var credential = new StoredCredential
            {
                Username = username.Trim(),
                Salt = Convert.ToBase64String(salt),
                PasswordHash = Hash(password, salt)
            };

            lock (_sync)
            {
                var directory = Path.GetDirectoryName(_credentialFile);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(
                    _credentialFile,
                    JsonConvert.SerializeObject(credential, Formatting.Indented),
                    Encoding.UTF8);
                _tokens.Clear();
            }
        }

        /// <summary>
        /// Confere usuário e senha e, quando válidos, emite um novo token temporário.
        /// </summary>
        public AuthenticationResult Authenticate(string username, string password)
        {
            lock (_sync)
            {
                var credential = ReadCredential();
                if (credential == null || string.IsNullOrWhiteSpace(username) || password == null ||
                    !string.Equals(credential.Username, username.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    !FixedTimeEquals(
                        Convert.FromBase64String(Hash(password, Convert.FromBase64String(credential.Salt))),
                        Convert.FromBase64String(credential.PasswordHash)))
                {
                    throw new BusinessRuleException("invalid_credentials", "Usuário ou senha inválidos.");
                }

                var token = Base64UrlEncode(RandomBytes(32));
                var expiresAt = DateTime.UtcNow.Add(_tokenLifetime);
                _tokens[token] = new TokenRecord
                {
                    Username = credential.Username,
                    ExpiresAtUtc = expiresAt
                };

                return new AuthenticationResult
                {
                    Token = token,
                    Username = credential.Username,
                    ExpiresAtUtc = expiresAt.ToString("O")
                };
            }
        }

        /// <summary>
        /// Valida a existência e a expiração de um token e devolve o usuário associado.
        /// </summary>
        public bool TryValidateToken(string token, out string username)
        {
            username = null;
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }

            lock (_sync)
            {
                TokenRecord record;
                if (!_tokens.TryGetValue(token, out record))
                {
                    return false;
                }

                if (record.ExpiresAtUtc <= DateTime.UtcNow)
                {
                    _tokens.Remove(token);
                    return false;
                }

                username = record.Username;
                return true;
            }
        }

        /// <summary>
        /// Lê e desserializa a credencial persistida, ou retorna nulo quando ainda não existe configuração.
        /// </summary>
        private StoredCredential ReadCredential()
        {
            if (!File.Exists(_credentialFile))
            {
                return null;
            }

            return JsonConvert.DeserializeObject<StoredCredential>(
                File.ReadAllText(_credentialFile, Encoding.UTF8));
        }

        /// <summary>
        /// Calcula o hash SHA-256 da senha combinada com o salt informado.
        /// </summary>
        private static string Hash(string password, byte[] salt)
        {
            // O enunciado diz "SHA1 (256 bits)"; SHA-1 possui 160 bits.
            // SHA-256 com salt atende ao tamanho solicitado sem persistir a senha.
            using (var sha = SHA256.Create())
            {
                var passwordBytes = Encoding.UTF8.GetBytes(password);
                var input = new byte[salt.Length + passwordBytes.Length];
                Buffer.BlockCopy(salt, 0, input, 0, salt.Length);
                Buffer.BlockCopy(passwordBytes, 0, input, salt.Length, passwordBytes.Length);
                return Convert.ToBase64String(sha.ComputeHash(input));
            }
        }

        /// <summary>
        /// Gera bytes aleatórios criptograficamente seguros para salts e tokens.
        /// </summary>
        private static byte[] RandomBytes(int length)
        {
            var bytes = new byte[length];
            using (var random = RandomNumberGenerator.Create())
            {
                random.GetBytes(bytes);
            }

            return bytes;
        }

        /// <summary>
        /// Compara dois vetores de bytes sem interromper a comparação na primeira diferença.
        /// </summary>
        private static bool FixedTimeEquals(byte[] first, byte[] second)
        {
            if (first == null || second == null || first.Length != second.Length)
            {
                return false;
            }

            var difference = 0;
            for (var index = 0; index < first.Length; index++)
            {
                difference |= first[index] ^ second[index];
            }

            return difference == 0;
        }

        /// <summary>
        /// Converte bytes para Base64 compatível com o uso em URLs e cabeçalhos HTTP.
        /// </summary>
        private static string Base64UrlEncode(byte[] value)
        {
            return Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        /// <summary>
        /// Garante que o usuário foi informado e que a senha atende ao tamanho mínimo.
        /// </summary>
        private static void ValidateCredentials(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
            {
                throw new BusinessRuleException("invalid_username", "Informe o usuário.");
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            {
                throw new BusinessRuleException("invalid_password", "A senha deve possuir pelo menos 8 caracteres.");
            }
        }

        private sealed class StoredCredential
        {
            public string Username { get; set; }
            public string Salt { get; set; }
            public string PasswordHash { get; set; }
        }

        private sealed class TokenRecord
        {
            public string Username { get; set; }
            public DateTime ExpiresAtUtc { get; set; }
        }
    }
}
