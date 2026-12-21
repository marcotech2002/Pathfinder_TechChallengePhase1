using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class CustomerPersistenceTests(MySqlIntegrationFixture fixture)
{
    [Fact]
    public async Task Migrations_AreAppliedToMySqlTestDatabase()
    {
        await using var db = fixture.CreateContext();

        var pendingMigrations = await db.Database.GetPendingMigrationsAsync();
        var appliedMigrations = await db.Database.GetAppliedMigrationsAsync();

        Assert.Empty(pendingMigrations);
        Assert.NotEmpty(appliedMigrations);
    }

    [Fact]
    public async Task Customer_CanBeInsertedAndReadBackWithOwnedDocumentAndNormalizedPhone()
    {
        var email = NewEmail();
        var document = NewDocument();
        var customer = new Customer(
            "Integration Test Customer",
            document,
            "+55 (11) 98765-4321",
            email);

        try
        {
            await using (var db = fixture.CreateContext())
            {
                db.Customers.Add(customer);
                await db.SaveChangesAsync();
            }

            await using var readDb = fixture.CreateContext();
            var reloaded = await readDb.Customers
                .SingleAsync(c => c.Email == email);

            Assert.Equal("+5511987654321", reloaded.Phone);
            Assert.Equal(document.Number, reloaded.Document.Number);
            Assert.Equal(document.Type, reloaded.Document.Type);
            Assert.Equal(
                customer.RegistrationDate.Ticks / 10,
                reloaded.RegistrationDate.Ticks / 10);
        }
        finally
        {
            await DeleteCustomersByEmailAsync(email);
        }
    }

    [Fact]
    public async Task Customers_WithSameDocument_AreRejectedByUniqueIndex()
    {
        var email1 = NewEmail();
        var email2 = NewEmail();
        var document = NewDocument();

        try
        {
            await using (var db = fixture.CreateContext())
            {
                db.Customers.Add(NewCustomer(document, email1));
                await db.SaveChangesAsync();
            }

            await using var duplicateDb = fixture.CreateContext();
            duplicateDb.Customers.Add(NewCustomer(document, email2));

            await Assert.ThrowsAsync<DbUpdateException>(
                () => duplicateDb.SaveChangesAsync());
        }
        finally
        {
            await DeleteCustomersByEmailAsync(email1, email2);
        }
    }

    [Fact]
    public async Task Customers_WithSameEmail_AreRejectedByUniqueIndex()
    {
        var email = NewEmail();
        var customer1 = NewCustomer(NewDocument(), email);
        var customer2 = NewCustomer(NewDocument(), email);

        try
        {
            await using (var db = fixture.CreateContext())
            {
                db.Customers.Add(customer1);
                await db.SaveChangesAsync();
            }

            await using var duplicateDb = fixture.CreateContext();
            duplicateDb.Customers.Add(customer2);

            await Assert.ThrowsAsync<DbUpdateException>(
                () => duplicateDb.SaveChangesAsync());
        }
        finally
        {
            await DeleteCustomersByEmailAsync(email);
        }
    }

    private async Task DeleteCustomersByEmailAsync(params string[] emails)
    {
        await using var db = fixture.CreateContext();
        var customers = await db.Customers
            .Where(c => emails.Contains(c.Email))
            .ToListAsync();

        if (customers.Count == 0) return;

        db.Customers.RemoveRange(customers);
        await db.SaveChangesAsync();
    }

    private static Customer NewCustomer(Document document, string email) =>
        new("Integration Test Customer", document, "+5511987654321", email);

    private static string NewEmail() => $"it-{Guid.NewGuid():N}@example.test";

    private static Document NewDocument()
    {
        var digits = Random.Shared.Next(100_000_000, 1_000_000_000)
            .ToString(System.Globalization.CultureInfo.InvariantCulture);
        var firstDigit = CalculateCheckDigit(digits, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var firstElevenDigits = digits + firstDigit;
        var secondDigit = CalculateCheckDigit(
            firstElevenDigits,
            [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);

        return new Document(firstElevenDigits + secondDigit, DocumentTypeEnum.CPF);
    }

    private static int CalculateCheckDigit(string digits, int[] weights)
    {
        var sum = digits.Select((digit, index) => (digit - '0') * weights[index]).Sum();
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
