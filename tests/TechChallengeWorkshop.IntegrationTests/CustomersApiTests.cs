using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Interface.Contracts.Customers;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class CustomersApiTests : IAsyncLifetime
{
    private const string Url = "/api/customers";

    // The API writes enums as text
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly MySqlIntegrationFixture _fixture;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;
    private readonly List<Guid> _createdIds = [];

    public CustomersApiTests(MySqlIntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = new ApiFactory(fixture.ConnectionString);
        _client = _factory.CreateAuthenticatedClient(UserRoleEnum.Attendant);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await using (var db = _fixture.CreateContext())
        {
            await db.Vehicles.Where(vehicle => _createdIds.Contains(vehicle.CustomerId)).ExecuteDeleteAsync();
            await db.Customers.Where(c => _createdIds.Contains(c.Id)).ExecuteDeleteAsync();
        }

        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Requests_WithoutTokenOrWithMechanicProfile_AreRejected()
    {
        using var anonymous = _factory.CreateClient();
        using var mechanic = _factory.CreateAuthenticatedClient(UserRoleEnum.Mechanic);

        using var withoutToken = await anonymous.GetAsync(Url);
        using var asMechanic = await mechanic.GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, asMechanic.StatusCode);
    }

    [Fact]
    public async Task Post_WithValidData_ReturnsCreatedAndTheCustomerCanBeRetrieved()
    {
        var cpf = NewCpf();

        using var response = await _client.PostAsJsonAsync(Url, Body(Formatted(cpf)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadAsync(response);
        Assert.Equal(cpf, created.DocumentNumber);
        Assert.EndsWith($"{Url}/{created.Id}", response.Headers.Location!.ToString());

        var retrieved = await GetAsync(created.Id);
        Assert.Equal(created.Id, retrieved.Id);
        Assert.Equal(created.Name, retrieved.Name);
    }

    [Fact]
    public async Task GetAll_ReturnsCustomerSummariesWithoutVehicles()
    {
        var created = await CreateCustomerAsync();

        using var response = await _client.GetAsync(Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var customer = document.RootElement.EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == created.Id);
        Assert.False(customer.TryGetProperty("vehicles", out _));
    }

    // Issue #5: the customer must be retrieved under the same id after updates
    [Fact]
    public async Task Put_PersistsTheChangesUnderTheSameId()
    {
        var created = await CreateCustomerAsync();
        var before = await GetAsync(created.Id);
        var newCpf = NewCpf();

        using var update = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            name = "Cliente Atualizado",
            document = new { documentType = "CPF", documentNumber = newCpf },
            phone = "+55 (11) 99999-9999",
            email = NewEmail()
        });

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var after = await GetAsync(created.Id);
        Assert.Equal(created.Id, after.Id);
        Assert.Equal("Cliente Atualizado", after.Name);
        Assert.Equal(newCpf, after.DocumentNumber);
        Assert.Equal("+5511999999999", after.Phone);
        Assert.Equal(before.RegistrationDate, after.RegistrationDate);

        await using var db = _fixture.CreateContext();
        var stored = await db.Customers.AsNoTracking().SingleAsync(c => c.Id == created.Id);
        Assert.Equal("Cliente Atualizado", stored.Name);
    }

    [Theory]
    [InlineData("52998224724", "CPF")]
    [InlineData("529.982.247", "CPF")]
    [InlineData("11111111111", "CPF")]
    [InlineData("11222333000180", "CNPJ")]
    [InlineData("11.222.333/0001-80", "CNPJ")]
    public async Task Post_WithInvalidDocument_ReturnsBadRequestForDocumentField(
        string number,
        string documentType)
    {
        using var response = await _client.PostAsJsonAsync(Url, Body(number, documentType));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Document.DocumentNumber", problem!.Errors.Keys);
        await using var db = _fixture.CreateContext();
        Assert.False(await db.Customers.AnyAsync(c => c.Document.Number == number));
    }

    [Fact]
    public async Task Post_WithValidFormattedCnpj_ReturnsCreated()
    {
        var cnpj = NewCnpj();

        using var response = await _client.PostAsJsonAsync(Url, Body(FormattedCnpj(cnpj), "CNPJ"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadAsync(response);
        Assert.Equal(cnpj, created.DocumentNumber);
    }

    [Fact]
    public async Task Put_WithInvalidDocument_ReturnsBadRequestForDocumentField()
    {
        var customer = await CreateCustomerAsync();

        using var response = await _client.PutAsJsonAsync($"{Url}/{customer.Id}", new
        {
            name = customer.Name,
            document = new { documentType = "CNPJ", documentNumber = "11.222.333/0001-80" },
            phone = customer.Phone,
            email = customer.Email
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Document.DocumentNumber", problem!.Errors.Keys);
    }

    [Fact]
    public async Task Post_WithDocumentAlreadyRegisteredInAnotherFormat_ReturnsConflict()
    {
        var cpf = NewCpf();
        await CreateCustomerAsync(cpf);

        using var duplicate = await _client.PostAsJsonAsync(Url, Body(Formatted(cpf)));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var problem = await duplicate.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Já existe um cliente com dados exclusivos conflitantes.", problem?.Detail);
    }

    [Fact]
    public async Task Put_WithTheDocumentOfAnotherCustomer_ReturnsConflictAndKeepsTheData()
    {
        var created = await CreateCustomerAsync();
        var other = await CreateCustomerAsync();

        using var conflict = await _client.PutAsJsonAsync($"{Url}/{created.Id}", new
        {
            name = created.Name,
            document = new { documentType = "CPF", documentNumber = other.DocumentNumber },
            phone = created.Phone,
            email = created.Email
        });

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal(created.DocumentNumber, (await GetAsync(created.Id)).DocumentNumber);
    }

    [Fact]
    public async Task Delete_RemovesTheCustomerAndThenReturnsNotFound()
    {
        var created = await CreateCustomerAsync();

        using var delete = await _client.DeleteAsync($"{Url}/{created.Id}");
        using var get = await _client.GetAsync($"{Url}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        var problem = await get.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Cliente não encontrado", problem?.Title);
    }

    [Fact]
    public async Task UnknownId_ReturnsNotFoundForGetPutAndDelete()
    {
        var id = Guid.NewGuid();

        using var get = await _client.GetAsync($"{Url}/{id}");
        using var put = await _client.PutAsJsonAsync($"{Url}/{id}", Body(NewCpf()));
        using var delete = await _client.DeleteAsync($"{Url}/{id}");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    private async Task<CustomerSummaryResponse> CreateCustomerAsync(string? cpf = null)
    {
        using var response = await _client.PostAsJsonAsync(Url, Body(cpf ?? NewCpf()));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await ReadAsync(response);
    }

    private async Task<CustomerResponse> GetAsync(Guid id) =>
        (await _client.GetFromJsonAsync<CustomerResponse>($"{Url}/{id}", Json))!;

    private async Task<CustomerSummaryResponse> ReadAsync(HttpResponseMessage response)
    {
        var customer = (await response.Content.ReadFromJsonAsync<CustomerSummaryResponse>(Json))!;
        _createdIds.Add(customer.Id);
        return customer;
    }

    private static object Body(string number, string documentType = "CPF") => new
    {
        name = "Cliente Teste",
        document = new { documentType, documentNumber = number },
        phone = "+5511987654321",
        email = NewEmail()
    };

    private static string NewEmail() => $"it-{Guid.NewGuid():N}@example.test";

    private static string Formatted(string cpf) =>
        $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}";

    private static string FormattedCnpj(string cnpj) =>
        $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}";

    private static string NewCnpj()
    {
        var digits = Random.Shared.NextInt64(100_000_000_000, 1_000_000_000_000)
            .ToString(CultureInfo.InvariantCulture);
        var first = CheckDigit(digits, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);

        return $"{digits}{first}{second}";
    }

    // Random valid CPF, so parallel runs never share a document
    private static string NewCpf()
    {
        var digits = Random.Shared.Next(100_000_000, 1_000_000_000).ToString(CultureInfo.InvariantCulture);
        var first = CheckDigit(digits, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CheckDigit(digits + first, [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return $"{digits}{first}{second}";
    }

    private static int CheckDigit(string digits, int[] weights)
    {
        var remainder = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum() % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
