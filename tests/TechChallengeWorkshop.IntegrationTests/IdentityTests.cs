using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Infrastructure.Identity;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class IdentityTests(MySqlIntegrationFixture fixture)
{
    private const string Email = "first.manager@oficina.com";
    private const string Password = "first-manager-password";

    [Fact]
    public void PasswordHasher_AcceptsOnlyTheOriginalPassword()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash(Password);

        Assert.DoesNotContain(Password, hash);
        Assert.NotEqual(hash, hasher.Hash(Password)); // Random salt
        Assert.True(hasher.Verify(Password, hash));
        Assert.False(hasher.Verify("wrong", hash));
        Assert.False(hasher.Verify(Password, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("short-key")]
    public void Api_WithMissingOrShortSigningKey_DoesNotStart(string key)
    {
        using var baseFactory = new ApiFactory(fixture.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(b => b.UseSetting("Jwt:Key", key));

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Fact]
    public async Task Startup_WithNoUsers_CreatesTheInitialManagerOnlyOnce()
    {
        await using var db = fixture.CreateContext();
        Assert.False(await db.Users.AnyAsync(), "This test needs an empty users table.");

        try
        {
            StartApi(Password);
            StartApi("another-manager-password");

            var user = Assert.Single(await db.Users.AsNoTracking().ToListAsync());
            Assert.Equal(Email, user.Email);
            Assert.Equal(UserRoleEnum.Manager, user.Role);
            Assert.True(new PasswordHasher().Verify(Password, user.PasswordHash));
        }
        finally
        {
            await db.Users.Where(u => u.Email == Email).ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData(User.PasswordMinLength)]
    [InlineData(User.PasswordMaxLength)]
    public async Task Startup_WithPasswordAtTheLimits_CreatesManagerWhoCanLogIn(int length)
    {
        await using var db = fixture.CreateContext();
        Assert.False(await db.Users.AnyAsync(), "This test needs an empty users table.");
        var password = new string('a', length);

        try
        {
            StartApi(password);

            await using var factory = new ApiFactory(fixture.ConnectionString);
            var response = await factory.CreateClient()
                .PostAsJsonAsync("/api/auth/login", new { email = Email, password });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            await db.Users.Where(u => u.Email == Email).ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData(User.PasswordMinLength - 1)]
    [InlineData(User.PasswordMaxLength + 1)]
    public async Task Startup_WithPasswordOutsideTheLimits_DoesNotStartOrCreateManager(int length)
    {
        await using var db = fixture.CreateContext();
        Assert.False(await db.Users.AnyAsync(), "This test needs an empty users table.");

        try
        {
            Assert.Throws<InvalidOperationException>(() => StartApi(new string('a', length)));

            Assert.False(await db.Users.AnyAsync());
        }
        finally
        {
            await db.Users.Where(u => u.Email == Email).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Users_WithDuplicateEmail_AreRejectedByTheDatabase()
    {
        var email = $"{Guid.NewGuid():N}@oficina.com";
        await using var db = fixture.CreateContext();
        db.Users.Add(new User("A", email, "hash", UserRoleEnum.Attendant));
        db.Users.Add(new User("B", email, "hash", UserRoleEnum.Mechanic));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private void StartApi(string password)
    {
        using var baseFactory = new ApiFactory(fixture.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(b => b
            .UseSetting("InitialManager:Email", Email)
            .UseSetting("InitialManager:Password", password));
        factory.CreateClient().Dispose();
    }
}
