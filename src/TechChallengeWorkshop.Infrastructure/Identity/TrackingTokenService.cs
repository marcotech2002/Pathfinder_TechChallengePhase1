using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using TechChallengeWorkshop.Application.Interfaces.Security;

namespace TechChallengeWorkshop.Infrastructure.Identity;

// The token is 32 bytes (256 bits) from the operating system's cryptographic generator, so it cannot be
// guessed or derived from the CPF/CNPJ, the license plate or the order's identifiers (issue #27).
// With that much randomness a fast hash is enough: unlike a password, there is nothing to brute-force,
// so a slow algorithm such as PBKDF2 would only make every lookup slower
public sealed class TrackingTokenService : ITrackingTokenService
{
    public const int TokenSizeInBytes = 32;

    public TrackingToken Generate()
    {
        // Base64Url: 43 characters, safe in URLs, headers and JSON without escaping
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenSizeInBytes));

        return new TrackingToken(value, Hash(value));
    }

    // Lowercase hexadecimal, the format ServiceOrder.AssignTrackingToken requires
    public string Hash(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
