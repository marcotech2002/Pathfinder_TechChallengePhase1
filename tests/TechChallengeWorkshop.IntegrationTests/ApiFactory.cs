using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;

namespace TechChallengeWorkshop.IntegrationTests;

public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-tests-signing-key-0123456789";
    public const string Issuer = "TechChallengeWorkshop";
    public const string Audience = "TechChallengeWorkshop.Admin";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:Key", SigningKey);
        builder.UseSetting("InitialManager:Email", "");

        // The API applies migrations at startup, so its effective connection is checked too
        builder.ConfigureServices(services => services.AddTestDatabaseGuard());
    }

    public HttpClient CreateAuthenticatedClient(UserRoleEnum role = UserRoleEnum.Manager) =>
        CreateAuthenticatedClient(new User("Test User", "test@oficina.com", "unused", role));

    public HttpClient CreateAuthenticatedClient(User user)
    {
        var token = Services.GetRequiredService<IAccessTokenGenerator>().Generate(user);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        return client;
    }
}
