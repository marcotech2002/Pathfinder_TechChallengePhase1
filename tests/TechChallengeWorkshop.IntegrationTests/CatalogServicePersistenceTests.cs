using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence;
using TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

namespace TechChallengeWorkshop.IntegrationTests;

[Collection(MySqlIntegrationCollection.Name)]
public sealed class CatalogServicePersistenceTests(MySqlIntegrationFixture fixture)
{
    [Theory]
    [InlineData("Inclui filtro")]
    [InlineData(null)]
    public async Task CatalogService_AfterCommit_CanBeReadBackById(string? description)
    {
        var catalogService = new CatalogService("Troca de óleo", description, new Money(120.50m), 45);

        try
        {
            await SaveAsync(catalogService);

            var reloaded = await FindAsync(catalogService.Id);

            Assert.NotNull(reloaded);
            Assert.Equal("Troca de óleo", reloaded.Name);
            Assert.Equal(description, reloaded.Description);
            Assert.Equal(new Money(120.50m), reloaded.Price);
            Assert.Equal(45, reloaded.EstimatedTimeInMinutes);
        }
        finally
        {
            await DeleteAsync(catalogService.Id);
        }
    }

    [Fact]
    public async Task GetByIdAsync_WithUnknownId_ReturnsNull()
    {
        Assert.Null(await FindAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Add_WithoutCommit_DoesNotPersist()
    {
        var catalogService = NewCatalogService();

        await using (var db = fixture.CreateContext())
        {
            new CatalogServiceRepository(db).Add(catalogService);
        }

        Assert.Null(await FindAsync(catalogService.Id));
    }

    [Fact]
    public async Task CommitAsync_WhenOneChangeFails_PersistsNone()
    {
        var existing = NewCatalogService();
        var valid = NewCatalogService();

        try
        {
            await SaveAsync(existing);

            await using (var db = fixture.CreateContext())
            {
                var repository = new CatalogServiceRepository(db);
                repository.Add(valid);
                repository.Add(existing); // Duplicate primary key

                await Assert.ThrowsAsync<DbUpdateException>(
                    () => new UnitOfWork(db).CommitAsync());
            }

            Assert.Null(await FindAsync(valid.Id));
        }
        finally
        {
            await DeleteAsync(existing.Id, valid.Id);
        }
    }

    private async Task SaveAsync(CatalogService catalogService)
    {
        await using var db = fixture.CreateContext();
        new CatalogServiceRepository(db).Add(catalogService);
        await new UnitOfWork(db).CommitAsync();
    }

    private async Task<CatalogService?> FindAsync(Guid id)
    {
        await using var db = fixture.CreateContext();
        return await new CatalogServiceRepository(db).GetByIdAsync(id);
    }

    private async Task DeleteAsync(params Guid[] ids)
    {
        await using var db = fixture.CreateContext();
        await db.CatalogServices.Where(s => ids.Contains(s.Id)).ExecuteDeleteAsync();
    }

    private static CatalogService NewCatalogService() =>
        new("Alinhamento", null, new Money(90m), 30);
}
