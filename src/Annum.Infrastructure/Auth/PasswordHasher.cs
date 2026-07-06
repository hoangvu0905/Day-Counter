using System.Security.Cryptography;
using Annum.Core.Interfaces;

namespace Annum.Infrastructure.Auth;

/// <summary>
/// PBKDF2 (Rfc2898) password hasher with a per-password random salt. The stored value is a
/// self-describing string "PBKDF2$iterations$saltB64$hashB64" so the iteration count and salt
/// travel with the hash and can evolve over time.
/// </summary>
public sealed class PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;   // 128-bit salt
    private const int KeySize = 32;    // 256-bit derived key
    private const int Iterations = 100_000;
    private const char Delimiter = '$';
    private const string Prefix = "PBKDF2";
    private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

    public string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, KeySize);

        return string.Join(
            Delimiter, Prefix, Iterations, Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split(Delimiter);
        if (parts.Length != 4 || parts[0] != Prefix || !int.TryParse(parts[1], out int iterations))
        {
            return false;
        }

        byte[] salt = Convert.FromBase64String(parts[2]);
        byte[] expected = Convert.FromBase64String(parts[3]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, Algorithm, expected.Length);

        // Constant-time comparison to avoid leaking information via timing.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
