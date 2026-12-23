using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Interfaces.Security;

public interface IAccessTokenGenerator
{
    AccessToken Generate(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
