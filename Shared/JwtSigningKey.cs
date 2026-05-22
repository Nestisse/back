using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Shared;

public static class JwtSigningKey
{
    private const int MinKeyBytes = 32;

    public static SymmetricSecurityKey Create(string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        var keyBytes = Encoding.UTF8.GetBytes(secret);
        if (keyBytes.Length < MinKeyBytes)
        {
            keyBytes = SHA256.HashData(keyBytes);
        }

        return new SymmetricSecurityKey(keyBytes);
    }
}
