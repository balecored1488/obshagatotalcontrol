using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TotalControl.Models;

namespace TotalControl.Infrastructure.Security
{
    /// <summary>Сервис выпуска JWT-токенов.</summary>
    public interface IJwtTokenService
    {
        (string Token, DateTime ExpiresAtUtc) CreateAccessToken(Users user, long? studentId, long? employeeId);
    }

    public class JwtTokenService : IJwtTokenService
    {
        private readonly JwtOptions _options;

        public JwtTokenService(IOptions<JwtOptions> options)
        {
            _options = options.Value;
        }

        public (string Token, DateTime ExpiresAtUtc) CreateAccessToken(Users user, long? studentId, long? employeeId)
        {
            if (string.IsNullOrWhiteSpace(_options.SigningKey))
            {
                throw new InvalidOperationException("Jwt:SigningKey не настроен.");
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Login),
                new(ClaimTypes.Role, user.RoleType.ToString()),
                new(ClaimTypesEx.UserId, user.Id.ToString()),
                new(ClaimTypesEx.Login, user.Login)
            };

            if (studentId.HasValue)
            {
                claims.Add(new Claim(ClaimTypesEx.StudentId, studentId.Value.ToString()));
            }

            if (employeeId.HasValue)
            {
                claims.Add(new Claim(ClaimTypesEx.EmployeeId, employeeId.Value.ToString()));
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                NotBefore = DateTime.UtcNow,
                IssuedAt = DateTime.UtcNow,
                Expires = expiresAt,
                SigningCredentials = credentials
            };

            var handler = new JsonWebTokenHandler();
            var token = handler.CreateToken(descriptor);
            return (token, expiresAt);
        }
    }

    /// <summary>Хеширование и проверка паролей (PBKDF2-HMACSHA256).</summary>
    public interface IPasswordHasher
    {
        string Hash(string password);

        bool Verify(string password, string storedHash);
    }

    public class PasswordHasher : IPasswordHasher
    {
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;
        private const string Prefix = "pbkdf2-sha256";

        public string Hash(string password)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(password);

            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        }

        public bool Verify(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            var parts = storedHash.Split('$');
            if (parts.Length != 4 ||
                !string.Equals(parts[0], Prefix, StringComparison.Ordinal) ||
                !int.TryParse(parts[1], out var iterations))
            {
                return false;
            }

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(parts[2]);
                expected = Convert.FromBase64String(parts[3]);
            }
            catch (FormatException)
            {
                return false;
            }

            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
    }
}
