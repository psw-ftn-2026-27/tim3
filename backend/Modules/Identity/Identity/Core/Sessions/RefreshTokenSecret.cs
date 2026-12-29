using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Identity.Core.Sessions;

// The token itself is known only to the browser; the database keeps its hash. A fast hash is
// enough, because the token is 256 random bits and cannot be guessed like a password.
public static class RefreshTokenSecret
{
    private const int LengthInBytes = 32;

    public static string Generate()
    {
        return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(LengthInBytes));
    }

    public static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
