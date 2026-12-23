using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TechChallengeWorkshop.Application.Interfaces.Security;

namespace TechChallengeWorkshop.Infrastructure.Identity;

public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    private readonly string _unknownUserHash;

    public PasswordHasher() => _unknownUserHash = Hash(Guid.NewGuid().ToString());

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string password, string? passwordHash)
    {
        var result = _hasher.VerifyHashedPassword(NoUser, passwordHash ?? _unknownUserHash, password);

        return passwordHash is not null && result != PasswordVerificationResult.Failed;
    }
}
