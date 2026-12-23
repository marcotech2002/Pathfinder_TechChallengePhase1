using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Interface.Contracts.CatalogServices;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class CatalogServicesApiTests : IDisposable
{
    private const string Url = "/api/catalog-services";

    private readonly MySqlIntegrationFixture _fixture;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CatalogServicesApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:DefaultConnection", fixture.ConnectionString));
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task Post_WithValidData_ReturnsCreatedAndCanBeRetrievedByLocation()
    {
        using var response = await _client.PostAsJsonAsync(Url, new
        {
            name = "Troca de óleo",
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
            Assert.Equal("Troca de óleo", retrieved!.Name);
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
    [InlineData(1, 0, "10000000000000000", "Price")]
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
    [InlineData(CatalogService.NameMaxLength, CatalogService.DescriptionMaxLength, "9999999999999999.99", int.MaxValue)]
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
