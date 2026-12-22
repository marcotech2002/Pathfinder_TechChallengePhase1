using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Identity;

// Creates the first manager when the users table is empty, so someone is able to log in.
// It never changes users that already exist
public sealed class InitialManagerSeeder(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IPasswordHasher passwordHasher,
    ILogger<InitialManagerSeeder> logger) : IHostedService
{
    public const string SectionName = "InitialManager";

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var section = configuration.GetSection(SectionName);
        var email = section["Email"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if ((await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any())
        {
            logger.LogWarning(
                "Initial manager not created: the database has pending migrations. Apply them and restart the API.");
            return;
        }

        if (await db.Users.AnyAsync(cancellationToken))
            return;

        if (password.Length is < User.PasswordMinLength or > User.PasswordMaxLength)
            throw new InvalidOperationException(
                $"'{SectionName}:Password' deve ter entre {User.PasswordMinLength} e {User.PasswordMaxLength} caracteres.");

        db.Users.Add(new User(
            section["Name"] ?? "Gestor",
            email,
            passwordHasher.Hash(password),
            UserRoleEnum.Manager));
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Initial manager created.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
