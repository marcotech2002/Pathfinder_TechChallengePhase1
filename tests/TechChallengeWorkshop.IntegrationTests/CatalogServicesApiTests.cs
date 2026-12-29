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
        using var put = await anonymous.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}", new { name = "Sem token", price = 10m, estimatedTimeInMinutes = 10 });

        Assert.Equal(HttpStatusCode.Unauthorized, post.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, get.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, list.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);

        using var delete = await anonymous.DeleteAsync($"{Url}/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);

        using var reactivate = await anonymous.PatchAsync($"{Url}/{Guid.NewGuid()}/reactivate", null);
        Assert.Equal(HttpStatusCode.Unauthorized, reactivate.StatusCode);
    }

    // Issue #12: after removal the service is not listed and cannot be retrieved as active,
    // while the record and its values are kept for the history that references it
    [Fact]
    public async Task Delete_RemovesTheServiceFromTheListingAndTheLookupButKeepsTheRecord()
    {
        var created = await CreateServiceAsync($"Remoção {Guid.NewGuid():N}");
        var kept = await CreateServiceAsync($"Mantido {Guid.NewGuid():N}");

        try
        {
            using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

            using var get = await _client.GetAsync($"{Url}/{created.Id}");
            Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
            var problem = await get.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Catalog service not found", problem?.Title);

            var listed = await _client.GetFromJsonAsync<List<CatalogServiceResponse>>(Url);
            Assert.DoesNotContain(listed!, s => s.Id == created.Id);
            Assert.Contains(kept, listed!);

            await using var db = _fixture.CreateContext();
            var stored = await db.CatalogServices.AsNoTracking().SingleAsync(s => s.Id == created.Id);
            Assert.False(stored.IsActive);
            Assert.Equal(
                (created.Name, created.Price, created.EstimatedTimeInMinutes),
                (stored.Name, stored.Price.Amount, stored.EstimatedTimeInMinutes));
        }
        finally
        {
            await DeleteServicesAsync(created.Id, kept.Id);
        }
    }

    [Fact]
    public async Task Delete_WithUnknownOrAlreadyRemovedId_ReturnsNotFound()
    {
        var created = await CreateServiceAsync($"Remoção dupla {Guid.NewGuid():N}");

        try
        {
            using var first = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var second = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var unknown = await _client.DeleteAsync($"{Url}/{Guid.NewGuid()}");

            Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
            var problem = await unknown.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Catalog service not found", problem?.Title);
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Fact]
    public async Task Put_OfARemovedService_ReturnsNotFoundAndKeepsTheRecord()
    {
        var created = await CreateServiceAsync($"Removido {Guid.NewGuid():N}");

        try
        {
            using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var put = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
            {
                name = $"Reeditado {Guid.NewGuid():N}",
                price = 1m,
                estimatedTimeInMinutes = 1
            });

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);

            await using var db = _fixture.CreateContext();
            var stored = await db.CatalogServices.AsNoTracking().SingleAsync(s => s.Id == created.Id);
            Assert.Equal((created.Name, created.Price, false), (stored.Name, stored.Price.Amount, stored.IsActive));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    // The name stays unique (ERD "nome UK"), including removed services: the conflict points to the
    // removed service, and reactivating it brings it back with the same identifier and data
    [Fact]
    public async Task Post_WithTheNameOfARemovedService_ReturnsConflictWithItsIdAndReactivationBringsItBack()
    {
        var created = await CreateServiceAsync($"Nome reservado {Guid.NewGuid():N}");

        try
        {
            using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var post = await _client.PostAsJsonAsync(Url, new { name = created.Name, price = 10m, estimatedTimeInMinutes = 10 });

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, post.StatusCode);
            var problem = await post.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Contains("removido", problem?.Detail);
            Assert.Contains(created.Id.ToString(), problem?.Detail);

            using var reactivate = await _client.PatchAsync($"{Url}/{created.Id}/reactivate", null);

            Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
            var listed = await _client.GetFromJsonAsync<List<CatalogServiceResponse>>(Url);
            Assert.Contains(created, listed!);

            await using var db = _fixture.CreateContext();
            Assert.Equal(1, await db.CatalogServices.CountAsync(s => s.Name == created.Name));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Fact]
    public async Task Reactivate_ActiveService_ReturnsNoContentAndUnknownIdReturnsNotFound()
    {
        var created = await CreateServiceAsync($"Já ativo {Guid.NewGuid():N}");

        try
        {
            using var active = await _client.PatchAsync($"{Url}/{created.Id}/reactivate", null);
            using var unknown = await _client.PatchAsync($"{Url}/{Guid.NewGuid()}/reactivate", null);

            Assert.Equal(HttpStatusCode.NoContent, active.StatusCode);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
            var problem = await unknown.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Catalog service not found", problem?.Title);
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task Reactivate_ByNonManagerProfile_ReturnsForbiddenAndKeepsTheServiceRemoved(UserRoleEnum role)
    {
        var created = await CreateServiceAsync($"Perfil reativação {Guid.NewGuid():N}");
        using var client = _factory.CreateAuthenticatedClient(role);

        try
        {
            using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var response = await client.PatchAsync($"{Url}/{created.Id}/reactivate", null);

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            using var get = await _client.GetAsync($"{Url}/{created.Id}");
            Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task Delete_ByNonManagerProfile_ReturnsForbiddenAndKeepsTheService(UserRoleEnum role)
    {
        var created = await CreateServiceAsync($"Perfil remoção {Guid.NewGuid():N}");
        using var client = _factory.CreateAuthenticatedClient(role);

        try
        {
            using var response = await client.DeleteAsync($"{Url}/{created.Id}");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    // Issue #11: valid changes are persisted and reflected in queries; the identifier cannot be changed
    [Fact]
    public async Task Put_PersistsTheChangesAndTheQueriesReflectThemUnderTheSameId()
    {
        var created = await CreateServiceAsync($"Edição {Guid.NewGuid():N}");
        var newName = $"Editado {Guid.NewGuid():N}";

        try
        {
            using var update = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
            {
                id = Guid.NewGuid(), // ignored: the id comes from the route only
                name = $"  {newName} ",
                description = "Quatro rodas",
                price = 150.75m,
                estimatedTimeInMinutes = 50
            });

            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            var expected = new CatalogServiceResponse(created.Id, newName, "Quatro rodas", 150.75m, 50);
            Assert.Equal(expected, await update.Content.ReadFromJsonAsync<CatalogServiceResponse>());
            Assert.Equal(expected, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));

            var listed = await _client.GetFromJsonAsync<List<CatalogServiceResponse>>(Url);
            Assert.Contains(expected, listed!);
            Assert.DoesNotContain(listed!, s => s.Name == created.Name);

            await using var db = _fixture.CreateContext();
            var stored = await db.CatalogServices.AsNoTracking().SingleAsync(s => s.Id == created.Id);
            Assert.Equal((newName, 150.75m, 50), (stored.Name, stored.Price.Amount, stored.EstimatedTimeInMinutes));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Fact]
    public async Task Put_KeepingItsOwnName_UpdatesTheOtherFields()
    {
        var created = await CreateServiceAsync($"Mesmo nome {Guid.NewGuid():N}");

        try
        {
            using var update = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
            {
                name = created.Name,
                price = 95m,
                estimatedTimeInMinutes = created.EstimatedTimeInMinutes
            });

            Assert.Equal(HttpStatusCode.OK, update.StatusCode);
            var retrieved = await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}");
            Assert.Equal(95m, retrieved!.Price);
            Assert.Null(retrieved.Description);
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Theory]
    [InlineData("", 100, 30, "Name")]
    [InlineData("Alinhamento", 0, 30, "Price")]
    [InlineData("Alinhamento", -1, 30, "Price")]
    [InlineData("Alinhamento", 10.999, 30, "Price")]
    [InlineData("Alinhamento", 100, 0, "EstimatedTimeInMinutes")]
    public async Task Put_WithInvalidData_ReturnsBadRequestNamingTheFieldAndKeepsTheService(
        string name, double price, int estimatedTimeInMinutes, string invalidField)
    {
        var created = await CreateServiceAsync($"Inválido {Guid.NewGuid():N}");

        try
        {
            using var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new { name, price, estimatedTimeInMinutes });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
            Assert.Equal(invalidField, Assert.Single(problem!.Errors).Key);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
    }

    [Fact]
    public async Task Put_WithTheNameOfAnotherService_ReturnsConflictAndKeepsTheService()
    {
        var created = await CreateServiceAsync($"Conflito A {Guid.NewGuid():N}");
        var other = await CreateServiceAsync($"Conflito B {Guid.NewGuid():N}");

        try
        {
            using var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
            {
                name = other.Name,
                price = created.Price,
                estimatedTimeInMinutes = created.EstimatedTimeInMinutes
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("Já existe um serviço com este nome.", problem?.Detail);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
        }
        finally
        {
            await DeleteServicesAsync(created.Id, other.Id);
        }
    }

    [Fact]
    public async Task Put_WithUnknownId_ReturnsProblemDetailsNotFound()
    {
        using var response = await _client.PutAsJsonAsync($"{Url}/{Guid.NewGuid()}", new
        {
            name = $"Inexistente {Guid.NewGuid():N}",
            price = 10m,
            estimatedTimeInMinutes = 10
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Catalog service not found", problem?.Title);
    }

    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task Put_ByNonManagerProfile_ReturnsForbiddenAndKeepsTheService(UserRoleEnum role)
    {
        var created = await CreateServiceAsync($"Perfil {Guid.NewGuid():N}");
        using var client = _factory.CreateAuthenticatedClient(role);

        try
        {
            using var response = await client.PutAsJsonAsync($"{Url}/{created.Id}", new
            {
                name = $"Alterado {Guid.NewGuid():N}",
                price = 1m,
                estimatedTimeInMinutes = 1
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(created, await _client.GetFromJsonAsync<CatalogServiceResponse>($"{Url}/{created.Id}"));
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
        }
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

    // Authorization runs before the handler: a profile that cannot create gets 403, never the 409
    // that would reveal the identifier of a removed service
    [Theory]
    [InlineData(UserRoleEnum.Attendant)]
    [InlineData(UserRoleEnum.Mechanic)]
    public async Task Post_ByNonManagerWithTheNameOfARemovedService_ReturnsForbiddenWithoutItsId(UserRoleEnum role)
    {
        var created = await CreateServiceAsync($"Removido sem permissão {Guid.NewGuid():N}");
        using var client = _factory.CreateAuthenticatedClient(role);

        try
        {
            using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
            using var post = await client.PostAsJsonAsync(Url, new { name = created.Name, price = 10m, estimatedTimeInMinutes = 10 });

            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
            Assert.DoesNotContain(created.Id.ToString(), await post.Content.ReadAsStringAsync());
        }
        finally
        {
            await DeleteServicesAsync(created.Id);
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

    private async Task<CatalogServiceResponse> CreateServiceAsync(string name)
    {
        using var response = await _client.PostAsJsonAsync(Url, new { name, price = 80m, estimatedTimeInMinutes = 20 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CatalogServiceResponse>())!;
    }

    private async Task DeleteServicesAsync(params Guid[] ids)
    {
        await using var db = _fixture.CreateContext();
        await db.CatalogServices.Where(s => ids.Contains(s.Id)).ExecuteDeleteAsync();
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
