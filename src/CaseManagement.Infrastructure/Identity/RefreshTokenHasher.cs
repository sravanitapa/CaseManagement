using System.Security.Cryptography;
using System.Text;

namespace CaseManagement.Infrastructure.Identity;

/// <summary>
/// Refresh tokens are credentials, so the database stores only a hash of them,
/// never the token itself. If the database is ever leaked, the stored values
/// cannot be used to get new access tokens.
/// </summary>
/// <remarks>
/// Plain SHA-256 is enough here (unlike for passwords) because the token is a
/// long random value (64 random bytes) that cannot be guessed, so there is
/// nothing for a slow, salted hash to protect against.
/// </remarks>
public static class RefreshTokenHasher
{
    /// <summary>Returns the SHA-256 hash of the token as 64 hexadecimal characters.</summary>
    public static string Hash(string refreshToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(refreshToken);

        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
        return Convert.ToHexString(hashBytes);
    }
}
