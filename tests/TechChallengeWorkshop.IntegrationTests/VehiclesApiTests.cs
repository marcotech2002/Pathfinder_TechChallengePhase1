using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Interface.Contracts.Customers;
using TechChallengeWorkshop.Interface.Contracts.Vehicles;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class VehiclesApiTests : IAsyncLifetime
{
    private const string Url = "/api/vehicles";
    private static readonly JsonSerializerOptions CustomerJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private readonly Customer _customer;

    public VehiclesApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _client = _factory.CreateAuthenticatedClient(UserRoleEnum.Attendant);
        _customer = new Customer("Cliente Veículos", NewCpf(), "+5511987654321", $"it-{Guid.NewGuid():N}@example.test");
    }

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        db.Customers.Add(_customer);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            await db.Vehicles.Where(v => v.CustomerId == _customer.Id).ExecuteDeleteAsync();
            await db.Customers.Where(c => c.Id == _customer.Id).ExecuteDeleteAsync();
        }

        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Requests_WithoutToken_AreRejected()
    {
        using var anonymous = _factory.CreateClient();

        using var withoutToken = await anonymous.GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
    }

    [Fact]
    public async Task Mechanic_CanReadVehicles()
    {
        var created = await CreateVehicleAsync(NewPlate());
        using var mechanic = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);

        using var list = await mechanic.GetAsync(Url);
        var retrieved = await mechanic.GetFromJsonAsync<VehicleResponse>($"{Url}/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Equal(created, retrieved);
    }

    [Fact]
    public async Task Mechanic_CannotCreateUpdateOrDeleteVehicles()
    {
        var created = await CreateVehicleAsync(NewPlate());
        using var mechanic = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);

        using var post = await mechanic.PostAsJsonAsync(Url, Body(NewPlate()));
        using var put = await mechanic.PutAsJsonAsync($"{Url}/{created.Id}", new { licensePlate = created.LicensePlate, brand = "VW", model = "Gol", year = 2015 });
        using var delete = await mechanic.DeleteAsync($"{Url}/{created.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, post.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
        var unchanged = await _client.GetFromJsonAsync<VehicleResponse>($"{Url}/{created.Id}");
        Assert.Equal(created, unchanged);
        await using var db = _fixture.CreateContext();
        Assert.Equal(1, await db.Vehicles.CountAsync(v => v.CustomerId == _customer.Id));
    }

    [Fact]
    public async Task Post_WithValidData_ReturnsCreatedWithTheNormalizedPlate()
    {
        var plate = NewPlate();
        using var response = await _client.PostAsJsonAsync(Url, Body(plate.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<VehicleResponse>();
        Assert.NotNull(created);
        Assert.Equal(plate, created.LicensePlate);
        Assert.Equal(_customer.Id, created.CustomerId);
        Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location!.ToString());

        var retrieved = await _client.GetFromJsonAsync<VehicleResponse>(response.Headers.Location);
        Assert.Equal(created, retrieved);
    }

    [Fact]
    public async Task GetCustomerById_ReturnsOnlyVehiclesAssociatedWithThatCustomer()
    {
        var expectedVehicle = await CreateVehicleAsync(NewPlate());
        var otherCustomer = new Customer(
            "Outro Cliente",
            NewCpf(),
            "+5511987654321",
            $"it-{Guid.NewGuid():N}@example.test");
        var otherCustomerVehicle = new Vehicle(
            otherCustomer.Id,
            new Plate(NewPlate()),
            "Fiat",
            "Uno",
            2010);

        try
        {
            await using (var db = _fixture.CreateContext())
            {
                db.Customers.Add(otherCustomer);
                db.Vehicles.Add(otherCustomerVehicle);
                await db.SaveChangesAsync();
            }

            var customer = await _client.GetFromJsonAsync<CustomerResponse>(
                $"/api/customers/{_customer.Id}",
                CustomerJson);

            Assert.NotNull(customer);
            var associatedVehicle = Assert.Single(customer.Vehicles);
            Assert.Equal(expectedVehicle.Id, associatedVehicle.Id);
            Assert.Equal(_customer.Id, associatedVehicle.CustomerId);
        }
        finally
        {
            await using var db = _fixture.CreateContext();
            await db.Vehicles.Where(vehicle => vehicle.CustomerId == otherCustomer.Id).ExecuteDeleteAsync();
            await db.Customers.Where(customer => customer.Id == otherCustomer.Id).ExecuteDeleteAsync();
        }
    }

    [Theory]
    [InlineData("LicensePlate", "ABC12345X")]
    [InlineData("LicensePlate", "INVALIDA")]
    [InlineData("Brand", "")]
    [InlineData("Model", "")]
    [InlineData("Year", "1885")]
    [InlineData("Year", "next+1")]
    [InlineData("CustomerId", "empty")]
    public async Task Post_WithInvalidField_ReturnsBadRequestAndDoesNotPersist(string field, string value)
    {
        var plate = NewPlate();
        var body = new Dictionary<string, object?>
        {
            ["customerId"] = _customer.Id,
            ["licensePlate"] = plate,
            ["brand"] = "Fiat",
            ["model"] = "Uno",
            ["year"] = 2010
        };
        body[char.ToLowerInvariant(field[0]) + field[1..]] = field switch
        {
            "Year" when value == "next+1" => Vehicle.MaxYear + 1,
            "Year" => int.Parse(value, CultureInfo.InvariantCulture),
            "CustomerId" => Guid.Empty,
            _ => value
        };

        using var response = await _client.PostAsJsonAsync(Url, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        await using var db = _fixture.CreateContext();
        Assert.False(await db.Vehicles.AnyAsync(v => v.CustomerId == _customer.Id));
    }

    [Fact]
    public async Task Post_WithOldPlateFormat_ReturnsCreated()
    {
        var plate = NewOldPlate();

        using var response = await _client.PostAsJsonAsync(Url, Body(plate.Insert(3, "-")));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<VehicleResponse>();
        Assert.Equal(plate, created?.LicensePlate);
    }

    [Theory]
    [InlineData("INVALIDA")]
    [InlineData("ABC-1D23")]
    public async Task Post_WithInvalidPlate_ReturnsBadRequestForLicensePlate(string plate)
    {
        using var response = await _client.PostAsJsonAsync(Url, Body(plate));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("LicensePlate", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Put_WithOldPlateFormat_ReturnsUpdatedVehicle()
    {
        var created = await CreateVehicleAsync(NewPlate());
        var oldPlate = NewOldPlate();

        using var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            licensePlate = oldPlate.Insert(3, "-"),
            brand = created.Brand,
            model = created.Model,
            year = created.Year
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<VehicleResponse>();
        Assert.Equal(oldPlate, updated?.LicensePlate);
    }

    [Fact]
    public async Task Put_WithInvalidPlate_ReturnsBadRequestForLicensePlate()
    {
        var created = await CreateVehicleAsync(NewPlate());

        using var response = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            licensePlate = "ABC-1D23",
            brand = created.Brand,
            model = created.Model,
            year = created.Year
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("LicensePlate", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Post_WithUnknownCustomer_ReturnsBadRequest()
    {
        using var response = await _client.PostAsJsonAsync(Url, Body(NewPlate(), customerId: Guid.NewGuid()));

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("CustomerId: o cliente informado não existe.", problem?.Detail);
    }

    [Fact]
    public async Task Post_WithPlateAlreadyRegisteredWithDifferentCasing_ReturnsConflict()
    {
        var plate = NewPlate();
        using var first = await _client.PostAsJsonAsync(Url, Body(plate));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var second = await _client.PostAsJsonAsync(Url, Body(plate.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Já existe um veículo com esta placa.", problem?.Detail);
    }

    [Fact]
    public async Task Put_UpdatesTheVehicleAndRejectsAPlateOfAnotherVehicle()
    {
        var created = await CreateVehicleAsync(NewPlate());
        var other = await CreateVehicleAsync(NewPlate());

        using var update = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            licensePlate = created.LicensePlate,
            brand = "VW",
            model = "Gol",
            year = 2015
        });
        using var conflict = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            licensePlate = other.LicensePlate,
            brand = "VW",
            model = "Gol",
            year = 2015
        });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<VehicleResponse>();
        Assert.Equal(("VW", "Gol", 2015), (updated!.Brand, updated.Model, updated.Year));
        Assert.Equal(_customer.Id, updated.CustomerId);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    [Fact]
    public async Task Delete_RemovesTheVehicleAndThenReturnsNotFound()
    {
        var created = await CreateVehicleAsync(NewPlate());

        using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
        using var get = await _client.GetAsync($"{Url}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        var problem = await get.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(StatusCodes.Status404NotFound, problem?.Status);
        Assert.Equal("Veículo não encontrado", problem?.Title);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFoundForGetPutAndDelete()
    {
        var id = Guid.NewGuid();

        using var get = await _client.GetAsync($"{Url}/{id}");
        using var put = await _client.PutAsJsonAsync($"{Url}/{id}", new { licensePlate = NewPlate(), brand = "Fiat", model = "Uno", year = 2010 });
        using var delete = await _client.DeleteAsync($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [Fact]
    public async Task DeletingACustomerWithVehicles_ReturnsConflictAndKeepsBoth()
    {
        var created = await CreateVehicleAsync(NewPlate());

        using var response = await _client.DeleteAsync($"/api/customers/{_customer.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var db = _fixture.CreateContext();
        Assert.True(await db.Customers.AnyAsync(c => c.Id == _customer.Id));
        Assert.True(await db.Vehicles.AnyAsync(v => v.Id == created.Id));
    }

    [Fact]
    public async Task VehicleTable_RejectsDuplicatePlatesThroughTheUniqueIndex()
    {
        var plate = new Plate(NewPlate());
        await using (var db = _fixture.CreateContext())
        {
            db.Vehicles.Add(new Vehicle(_customer.Id, plate, "Fiat", "Uno", 2010));
            await db.SaveChangesAsync();
        }

        await using var duplicateDb = _fixture.CreateContext();
        duplicateDb.Vehicles.Add(new Vehicle(_customer.Id, plate, "VW", "Gol", 2015));

        await Assert.ThrowsAsync<DbUpdateException>(() => duplicateDb.SaveChangesAsync());
    }

    private async Task<VehicleResponse> CreateVehicleAsync(string plate)
    {
        using var response = await _client.PostAsJsonAsync(Url, Body(plate));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<VehicleResponse>())!;
    }

    private object Body(string plate, Guid? customerId = null) => new
    {
        customerId = customerId ?? _customer.Id,
        licensePlate = plate,
        brand = "Fiat",
        model = "Uno",
        year = 2010
    };

    private static string NewOldPlate()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char Letter() => letters[Random.Shared.Next(letters.Length)];

        return $"{Letter()}{Letter()}{Letter()}{Random.Shared.Next(1000, 10000)}";
    }

    // Random Mercosul plate (ABC1D23), so parallel runs never share a plate
    private static string NewPlate()
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        char Letter() => letters[Random.Shared.Next(letters.Length)];
        char Digit() => (char)('0' + Random.Shared.Next(10));

        return string.Concat(Letter(), Letter(), Letter(), Digit(), Letter(), Digit(), Digit());
    }

    private static Document NewCpf()
    {
        var digits = Random.Shared.Next(100_000_000, 1_000_000_000).ToString(CultureInfo.InvariantCulture);
        var first = CheckDigit(digits, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return new Document($"{digits}{first}{second}", DocumentTypeEnum.CPF);
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
