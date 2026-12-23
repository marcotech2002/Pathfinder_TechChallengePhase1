using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Application.Features.Auth.Login;

public sealed class LoginHandler(
    IUserRepository repository,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator tokenGenerator)
{
    public async Task<LoginResponse?> HandleAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        var user = await repository.GetByEmailAsync(User.NormalizeEmail(command.Email), cancellationToken);
        var passwordMatches = passwordHasher.Verify(command.Password, user?.PasswordHash);

        if (user is null || !passwordMatches || !user.IsActive)
            return null;

        var token = tokenGenerator.Generate(user);

        return new LoginResponse(token.Value, "Bearer", token.ExpiresAt);
    }
}
