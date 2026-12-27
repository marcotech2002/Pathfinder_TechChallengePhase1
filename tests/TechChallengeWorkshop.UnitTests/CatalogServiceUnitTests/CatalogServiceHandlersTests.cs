using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServices;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.CatalogServiceUnitTests;

public class CatalogServiceHandlersTests
{
    private readonly FakeRepository _repository = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Create_WithValidCommand_AddsAndCommitsOnce()
    {
        var handler = new CreateCatalogServiceHandler(_repository, _unitOfWork);

        var response = await handler.HandleAsync(new("Troca de óleo", "Inclui filtro", 120.50m, 45));

        var saved = Assert.Single(_repository.Items);
        Assert.Equal(saved.Id, response.Id);
        Assert.Equal("Troca de óleo", response.Name);
        Assert.Equal("Inclui filtro", response.Description);
        Assert.Equal(120.50m, response.Price);
        Assert.Equal(45, response.EstimatedTimeInMinutes);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithOutOfRangeCommand_DoesNotAddOrCommit()
    {
        var handler = new CreateCatalogServiceHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<ValidationException>(
            () => handler.HandleAsync(new("Troca de óleo", null, 0m, 45)));

        Assert.Empty(_repository.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithExcessPricePrecision_DoesNotAddOrCommit()
    {
        var handler = new CreateCatalogServiceHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<ValidationException>(
            () => handler.HandleAsync(new("Troca de óleo", null, 10.999m, 45)));

        Assert.Empty(_repository.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Create_WithExistingName_ThrowsConflictAndDoesNotAddOrCommit()
    {
        _repository.Add(new CatalogService("Troca de óleo", null, new Money(90m), 30));
        var handler = new CreateCatalogServiceHandler(_repository, _unitOfWork);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.HandleAsync(new("  Troca de óleo  ", null, 120m, 45)));

        Assert.Single(_repository.Items);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task GetById_WithExistingId_ReturnsCatalogService()
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        _repository.Add(existing);

        var response = await new GetCatalogServiceByIdHandler(_repository).HandleAsync(new(existing.Id));

        Assert.NotNull(response);
        Assert.Equal(existing.Id, response.Id);
        Assert.Equal("Alinhamento", response.Name);
    }

    [Fact]
    public async Task GetById_WithUnknownId_ReturnsNull()
    {
        Assert.Null(await new GetCatalogServiceByIdHandler(_repository).HandleAsync(new(Guid.NewGuid())));
    }

    [Fact]
    public async Task GetAll_ReturnsEveryServiceWithItsData()
    {
        _repository.Add(new CatalogService("Alinhamento", "Com balanceamento", new Money(90m), 30));
        _repository.Add(new CatalogService("Troca de óleo", null, new Money(120.50m), 45));

        var response = await new GetCatalogServicesHandler(_repository).HandleAsync(new());

        Assert.Equal(
            [("Alinhamento", "Com balanceamento", 90m, 30), ("Troca de óleo", (string?)null, 120.50m, 45)],
            response.Select(s => (s.Name, s.Description, s.Price, s.EstimatedTimeInMinutes)));
        Assert.Equal(_repository.Items.Select(s => s.Id), response.Select(s => s.Id));
    }

    [Fact]
    public async Task GetAll_WithEmptyCatalog_ReturnsEmptyList()
    {
        Assert.Empty(await new GetCatalogServicesHandler(_repository).HandleAsync(new()));
    }

    private sealed class FakeRepository : ICatalogServiceRepository
    {
        public List<CatalogService> Items { get; } = [];

        public void Add(CatalogService catalogService) => Items.Add(catalogService);

        public Task<bool> ExistsByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.Name == name));

        public Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(s => s.Id == id));

        public Task<IReadOnlyList<CatalogService>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CatalogService>>(Items.ToList());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }
}
