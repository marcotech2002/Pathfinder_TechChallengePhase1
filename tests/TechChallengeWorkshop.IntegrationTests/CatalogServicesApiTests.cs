using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Features.CatalogServices;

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
        var response = await _client.PostAsJsonAsync(Url, new
        {
            name = "Troca de óleo",
            description = "Inclui filtro",
            price = 120.50m,
            estimatedTimeInMinutes = 45
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CatalogServiceResponse>();
        Assert.NotNull(created);

        try
        {
            Assert.NotNull(response.Headers.Location);
            Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location.ToString());

            var retrieved = await _client.GetFromJsonAsync<CatalogServiceResponse>(response.Headers.Location);

            Assert.Equal(created, retrieved);
            Assert.Equal("Troca de óleo", retrieved!.Name);
            Assert.Equal(120.50m, retrieved.Price);
        }
        finally
        {
            await using var db = _fixture.CreateContext();
            await db.CatalogServices.Where(s => s.Id == created.Id).ExecuteDeleteAsync();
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

    [Fact]
    public async Task Get_WithUnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"{Url}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
