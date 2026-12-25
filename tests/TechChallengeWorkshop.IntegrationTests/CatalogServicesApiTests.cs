using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.CatalogServices;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class CatalogServicesApiTests : IDisposable
{
    private const string Url = "/api/catalog-services";

    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public CatalogServicesApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _client = _factory.CreateAuthenticatedClient();
    }

    [Fact]
    public async Task Requests_WithoutToken_ReturnUnauthorized()
    {
        using var anonymous = _factory.CreateClient();

        using var post = await anonymous.PostAsJsonAsync(Url, new { name = "Sem token", price = 10m, estimatedTimeInMinutes = 10 });
        using var get = await anonymous.GetAsync($"{Url}/{Guid.NewGuid()}");
        using var list = await anonymous.GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
    }

    [Fact]
    public async Task GetAll_ReturnsTheRegisteredServicesOrderedByNameToEveryProfile()
    {
        // Unique prefix: other tests may leave services in the shared database while they run
        var prefix = $"Listagem {Guid.NewGuid():N}";
        var bodies = new[]
        {
            new { name = $"{prefix} C", description = (string?)"Inclui filtro", price = 120.50m, estimatedTimeInMinutes = 45 },
            new { name = $"{prefix} A", description = (string?)null, price = 80m, estimatedTimeInMinutes = 20 },
            new { name = $"{prefix} B", description = (string?)"Quatro rodas", price = 99.90m, estimatedTimeInMinutes = 30 }
        };

        try
        {
            var created = new List<CatalogServiceResponse>();
            foreach (var body in bodies)
            {
                using var post = await _client.PostAsJsonAsync(Url, body);
                Assert.Equal(HttpStatusCode.Created, post.StatusCode);
                created.Add((await post.Content.ReadFromJsonAsync<CatalogServiceResponse>())!);
            }

            foreach (var role in new[] { UserRoleEnum.Manager, UserRoleEnum.Attendant, UserRoleEnum.Mechanic })
            {
                using var reader = _factory.CreateAuthenticatedClient(role);
                var listed = await reader.GetFromJsonAsync<List<CatalogServiceResponse>>(Url);

                var ours = listed!.Where(s => s.Name.StartsWith(prefix, StringComparison.Ordinal)).ToList();
                Assert.Equal([$"{prefix} A", $"{prefix} B", $"{prefix} C"], ours.Select(s => s.Name));
                Assert.Equal(created.OrderBy(s => s.Name, StringComparer.Ordinal), ours);
            }
        }
        finally
        {
            await using var db = _fixture.CreateContext();
            await db.CatalogServices.Where(s => s.Name.StartsWith(prefix)).ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task NonManagerProfiles_CanReadTheCatalogButCannotCreate(UserRoleEnum role)
    {
        var name = $"Sem permissão {Guid.NewGuid():N}";
        using var client = _factory.CreateAuthenticatedClient(role);

        using var post = await client.PostAsJsonAsync(Url, new { name, price = 10m, estimatedTimeInMinutes = 10 });
        using var get = await client.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

        await using var db = _fixture.CreateContext();
        Assert.False(await db.CatalogServices.AnyAsync(s => s.Name == name));
    }

    [Fact]
    public async Task NonManagerProfiles_CanReadAServiceCreatedByTheManager()
    {
        var name = $"Leitura {Guid.NewGuid():N}";
        using var post = await _client.PostAsJsonAsync(Url, new { name, price = 10m, estimatedTimeInMinutes = 10 });

        try
        {
            Assert.Equal(HttpStatusCode.Created, post.StatusCode);

            foreach (var role in new[] { UserRoleEnum.Attendant, UserRoleEnum.Mechanic })
            {
                using var reader = _factory.CreateAuthenticatedClient(role);
                using var get = await reader.GetAsync(post.Headers.Location);
                Assert.Equal(HttpStatusCode.OK, get.StatusCode);
            }
        }
        finally
        {
            await using var db = _fixture.CreateContext();
            await db.CatalogServices.Where(s => s.Name == name).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Post_WithValidData_ReturnsCreatedAndCanBeRetrievedByLocation()
    {
        var name = $"Troca de óleo {Guid.NewGuid():N}";
        using var response = await _client.PostAsJsonAsync(Url, new
        {
            name,
            description = "Inclui filtro",
            price = 120.50m,
            estimatedTimeInMinutes = 45
        });
        Guid? createdId = null;

        try
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<CatalogServiceResponse>();
            createdId = created?.Id;
            Assert.NotNull(created);
            Assert.NotNull(response.Headers.Location);
            Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location.ToString());

            var retrieved = await _client.GetFromJsonAsync<CatalogServiceResponse>(response.Headers.Location);

            Assert.Equal(created, retrieved);
            Assert.Equal(name, retrieved!.Name);
            Assert.Equal(120.50m, retrieved.Price);
        }
        finally
        {
            await DeleteCreatedServiceAsync(response, createdId);
        }
    }

    [Theory]
    [InlineData("", 100, 30, "Name")]
    [InlineData("   ", 100, 30, "Name")]
    [InlineData("Alinhamento", 0, 30, "Price")]
    [InlineData("Alinhamento", -1, 30, "Price")]
    [InlineData("Alinhamento", 10.999, 30, "Price")]
    [InlineData("Alinhamento", 100, 0, "EstimatedTimeInMinutes")]
    [InlineData("Alinhamento", 100, -1, "EstimatedTimeInMinutes")]
    public async Task Post_WithInvalidData_ReturnsBadRequestNamingTheField(
        string name, double price, int estimatedTimeInMinutes, string invalidField)
    {
        var response = await _client.PostAsJsonAsync(Url, new { name, price, estimatedTimeInMinutes });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(invalidField, Assert.Single(problem!.Errors).Key);
    }

    [Theory]
    [InlineData(CatalogService.NameMaxLength + 1, 0, "100", "Name")]
    [InlineData(1, CatalogService.DescriptionMaxLength + 1, "100", "Description")]
    [InlineData(1, 0, "10000000000", "Price")]
    public async Task Post_AboveMaximumLimits_ReturnsBadRequestNamingTheField(
        int nameLength, int descriptionLength, string price, string invalidField)
    {
        var response = await _client.PostAsJsonAsync(Url, new
        {
            name = new string('a', nameLength),
            description = new string('b', descriptionLength),
            price = decimal.Parse(price, CultureInfo.InvariantCulture),
            estimatedTimeInMinutes = 30
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal(invalidField, Assert.Single(problem!.Errors).Key);
    }

    [Theory]
    [InlineData(1, 0, "0.01", 1)]
    [InlineData(CatalogService.NameMaxLength, CatalogService.DescriptionMaxLength, "9999999999.99", int.MaxValue)]
    public async Task Post_AtTheLimits_ReturnsCreated(
        int nameLength, int descriptionLength, string price, int estimatedTimeInMinutes)
    {
        using var response = await _client.PostAsJsonAsync(Url, new
        {
            name = new string('a', nameLength),
            description = new string('b', descriptionLength),
            price = decimal.Parse(price, CultureInfo.InvariantCulture),
            estimatedTimeInMinutes
        });
        Guid? createdId = null;

        try
        {
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<CatalogServiceResponse>();
            createdId = created?.Id;
            Assert.NotNull(created);

            await using var db = _fixture.CreateContext();
            Assert.Equal(1, await db.CatalogServices.Where(s => s.Id == created.Id).CountAsync());
        }
        finally
        {
            await DeleteCreatedServiceAsync(response, createdId);
        }
    }

    [Fact]
    public async Task Post_WithDuplicateName_ReturnsConflict()
    {
        var name = $"Balanceamento {Guid.NewGuid():N}";
        var body = new { name, price = 80m, estimatedTimeInMinutes = 20 };
        using var first = await _client.PostAsJsonAsync(Url, body);

        try
        {
            Assert.Equal(HttpStatusCode.Created, first.StatusCode);

            using var second = await _client.PostAsJsonAsync(Url, body);

            Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
            Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
            var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Já existe um serviço com este nome.", problem?.Detail);
        }
        finally
        {
            await using var db = _fixture.CreateContext();
            await db.CatalogServices.Where(s => s.Name == name).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task Get_WithUnknownId_ReturnsProblemDetailsNotFound()
    {
        using var response = await _client.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(StatusCodes.Status404NotFound, problem?.Status);
        Assert.Equal("Catalog service not found", problem?.Title);
    }

    private async Task DeleteCreatedServiceAsync(HttpResponseMessage response, Guid? createdId)
    {
        if (createdId is null && response.Headers.Location is { } location)
        {
            var lastSegment = location.Segments.LastOrDefault()?.Trim('/');
            if (Guid.TryParse(lastSegment, out var idFromLocation))
                createdId = idFromLocation;
        }

        if (createdId is not Guid id)
            return;

        await using var db = _fixture.CreateContext();
        await db.CatalogServices.Where(service => service.Id == id).ExecuteDeleteAsync();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
