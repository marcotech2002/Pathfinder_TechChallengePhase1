using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using TechChallengeWorkshop.Application.Features.Auth.Login;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Infrastructure.Identity;
using TechChallengeWorkshop.Interface.Controllers;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class AuthApiTests(MySqlIntegrationFixture fixture) : IAsyncLifetime
{
    private const string LoginUrl = "/api/auth/login";
    private const string ProtectedUrl = "/api/auth/me";
    private const string Password = "correct-test-password";

    private readonly ApiFactory _factory = new(fixture.ConnectionString);
    private readonly User _user = new(
        "Ana Gestora", $"{Guid.NewGuid():N}@oficina.com", new PasswordHasher().Hash(Password), UserRoleEnum.Manager);

    public async Task InitializeAsync()
    {
        await using var db = fixture.CreateContext();
        db.Users.Add(_user);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await using var db = fixture.CreateContext();
        await db.Users.Where(u => u.Id == _user.Id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAcceptedByProtectedEndpoint()
    {
        var client = _factory.CreateClient();
        var before = DateTimeOffset.UtcNow;

        var response = await client.PostAsJsonAsync(LoginUrl, new { email = _user.Email.ToUpperInvariant(), password = Password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal("Bearer", login!.TokenType);
        Assert.InRange(login.ExpiresAt, before.AddMinutes(59), before.AddMinutes(61));

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var me = await client.GetFromJsonAsync<AuthenticatedUserResponse>(ProtectedUrl);
        Assert.Equal(new AuthenticatedUserResponse(_user.Id.ToString(), "Ana Gestora", "Manager"), me);
    }

    [Fact]
    public async Task Login_WithWrongPasswordOrUnknownEmail_ReturnsTheSameUnauthorizedResponse()
    {
        var client = _factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync(LoginUrl, new { email = _user.Email, password = "wrong" });
        var unknownEmail = await client.PostAsJsonAsync(LoginUrl, new { email = "nobody@oficina.com", password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var first = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var second = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("E-mail ou senha inválidos.", first!.Detail);
        Assert.Equal((first.Title, first.Detail), (second!.Title, second.Detail));
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsTheSameResponseAsInvalidCredentials()
    {
        await using (var db = fixture.CreateContext())
        {
            var user = await db.Users.SingleAsync(u => u.Id == _user.Id);
            Assert.True(user.IsActive);
            user.Deactivate();
            await db.SaveChangesAsync();
        }

        var response = await _factory.CreateClient().PostAsJsonAsync(LoginUrl, new { email = _user.Email, password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("E-mail ou senha inválidos.", problem!.Detail);
    }

    [Theory]
    [InlineData("", "password", "Email")]
    [InlineData("ana@oficina.com", "", "Password")]
    public async Task Login_WithMissingField_ReturnsBadRequestNamingTheField(string email, string password, string field)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(LoginUrl, new { email, password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(field, Assert.Single(problem!.Errors).Key);
    }

    [Theory]
    [InlineData(User.PasswordMaxLength, HttpStatusCode.Unauthorized)]
    [InlineData(User.PasswordMaxLength + 1, HttpStatusCode.BadRequest)]
    public async Task Login_ChecksCredentialsOnlyUpToTheMaximumPasswordLength(int length, HttpStatusCode expected)
    {
        var response = await _factory.CreateClient()
            .PostAsJsonAsync(LoginUrl, new { email = _user.Email, password = new string('a', length) });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorizedProblem()
    {
        var response = await _factory.CreateClient().GetAsync(ProtectedUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task UnmappedRoute_ReturnsLocalizedGenericNotFoundProblem()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken());
        using var response = await client.GetAsync("/unmapped-route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Recurso não encontrado", problem?.Title);
        Assert.Equal("O recurso solicitado não foi encontrado.", problem?.Detail);
    }

    public static TheoryData<string, string> RejectedTokens() => new()
    {
        { "malformed", "not-a-token" },
        { "expired", CreateToken(expiresInSeconds: -1) },
        { "other key", CreateToken(key: "another-signing-key-that-is-long-enough") },
        { "other issuer", CreateToken(issuer: "someone-else") },
        { "other audience", CreateToken(audience: "someone-else") },
        { "unsigned", CreateUnsignedToken() },
        { "changed payload", ChangeRole(CreateToken()) }
    };

    [Theory]
    [MemberData(nameof(RejectedTokens))]
    public async Task ProtectedEndpoint_WithRejectedToken_ReturnsUnauthorized(string reason, string token)
    {
        Assert.NotEmpty(reason);
        Assert.Equal(HttpStatusCode.Unauthorized, await GetProtectedStatusAsync(token));
    }

    [Fact]
    public async Task ProtectedEndpoint_WithTokenBuiltLikeTheRejectedOnes_IsAcceptedWhenNothingIsWrong() =>
        Assert.Equal(HttpStatusCode.OK, await GetProtectedStatusAsync(CreateToken()));

    // Every public endpoint must be listed here on purpose. Tracking is public by design (issue #25):
    // the customer presents a tracking token instead of signing in
    [Fact]
    public void Controllers_OnlyLoginAndTrackingAllowAnonymousAccess()
    {
        _ = _factory.CreateClient();

        var anonymousActions = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.Metadata.GetMetadata<ControllerActionDescriptor>())
            .Where(a => a is not null)
            .Select(a => $"{a!.ControllerName}.{a.ActionName}")
            .Order();

        Assert.Equal(["Auth.Login", "Tracking.Track"], anonymousActions);
    }

    [Fact]
    public async Task OpenApi_IsPublicAndDescribesTheBearerRequirement()
    {
        var document = await _factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var scheme = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());

        var paths = document.GetProperty("paths");
        var requirement = paths.GetProperty(ProtectedUrl).GetProperty("get").GetProperty("security")[0];
        Assert.True(requirement.TryGetProperty("Bearer", out _));
        Assert.False(paths.GetProperty(LoginUrl).GetProperty("post").TryGetProperty("security", out _));
    }

    private async Task<HttpStatusCode> GetProtectedStatusAsync(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await client.GetAsync(ProtectedUrl)).StatusCode;
    }

    private static Dictionary<string, object> Claims() => new()
    {
        ["sub"] = Guid.NewGuid().ToString(),
        ["name"] = "Test",
        ["role"] = "Attendant"
    };

    private static string CreateToken(
        string key = ApiFactory.SigningKey,
        string issuer = ApiFactory.Issuer,
        string audience = ApiFactory.Audience,
        int expiresInSeconds = 300) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = DateTime.UtcNow.AddMinutes(-10),
            Expires = DateTime.UtcNow.AddSeconds(expiresInSeconds),
            Claims = Claims(),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
        });

    private static string CreateUnsignedToken() =>
        new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiFactory.Issuer,
            Audience = ApiFactory.Audience,
            Expires = DateTime.UtcNow.AddMinutes(5),
            Claims = Claims()
        });

    private static string ChangeRole(string token)
    {
        var parts = token.Split('.');
        var payload = Base64UrlEncoder.Decode(parts[1]).Replace("Attendant", "Manager");
        return $"{parts[0]}.{Base64UrlEncoder.Encode(payload)}.{parts[2]}";
    }
}
