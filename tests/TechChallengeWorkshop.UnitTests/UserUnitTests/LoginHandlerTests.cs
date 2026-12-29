using TechChallengeWorkshop.Application.Features.Auth.Login;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.UnitTests.UserUnitTests;

public class LoginHandlerTests
{
    private static readonly DateTimeOffset ExpiresAt = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeHasher _hasher = new();
    private readonly User _user = new("Ana", "ana@oficina.com", "hash:correct", UserRoleEnum.Manager);
    private readonly LoginHandler _handler;

    public LoginHandlerTests() => _handler = new LoginHandler(
        new FakeRepository(_user),
        _hasher,
        new FakeTokenGenerator());

    [Theory]
    [InlineData("ana@oficina.com")]
    [InlineData(" ANA@Oficina.com ")]
    public async Task HandleAsync_WithValidCredentials_ReturnsToken(string email)
    {
        var response = await _handler.HandleAsync(new LoginCommand(email, "correct"));

        Assert.Equal(new LoginResponse("token-Ana", "Bearer", ExpiresAt), response);
    }

    [Fact]
    public async Task HandleAsync_WithWrongPassword_ReturnsNull() =>
        Assert.Null(await _handler.HandleAsync(new LoginCommand("ana@oficina.com", "wrong")));

    [Fact]
    public async Task HandleAsync_WithInactiveUser_ReturnsNull()
    {
        _user.Deactivate();

        Assert.Null(await _handler.HandleAsync(new LoginCommand("ana@oficina.com", "correct")));
    }

    [Fact]
    public async Task HandleAsync_WithUnknownEmail_ReturnsNullAfterCheckingThePassword()
    {
        Assert.Null(await _handler.HandleAsync(new LoginCommand("x@oficina.com", "correct")));
        Assert.Equal(1, _hasher.Verifications);
    }

    [Fact]
    public void LoginCommand_ToString_DoesNotExposeThePassword() =>
        Assert.DoesNotContain("s3cret", new LoginCommand("ana@oficina.com", "s3cret").ToString());

    private sealed class FakeRepository(User user) : IUserRepository
    {
        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
            Task.FromResult(email == user.Email ? user : null);
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public int Verifications { get; private set; }

        public string Hash(string password) => $"hash:{password}";

        public bool Verify(string password, string? passwordHash)
        {
            Verifications++;
            return passwordHash == Hash(password);
        }
    }

    private sealed class FakeTokenGenerator : IAccessTokenGenerator
    {
        public AccessToken Generate(User user) => new($"token-{user.Name}", ExpiresAt);
    }
}
