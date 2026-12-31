using System.ComponentModel.DataAnnotations;
using TechChallengeWorkshop.Application.Exceptions;
using TechChallengeWorkshop.Application.Features.CatalogServices.CreateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServiceById;
using TechChallengeWorkshop.Application.Features.CatalogServices.GetCatalogServices;
using TechChallengeWorkshop.Application.Features.CatalogServices.ReactivateCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.RemoveCatalogService;
using TechChallengeWorkshop.Application.Features.CatalogServices.UpdateCatalogService;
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
    public async Task Create_WithTheNameOfARemovedService_ThrowsConflictPointingToItsReactivation()
    {
        var removed = new CatalogService("Troca de óleo", null, new Money(90m), 30);
        removed.Deactivate();
        _repository.Add(removed);
        var handler = new CreateCatalogServiceHandler(_repository, _unitOfWork);

        var conflict = await Assert.ThrowsAsync<ConflictException>(
            () => handler.HandleAsync(new("Troca de óleo", null, 120m, 45)));

        Assert.Contains("removido", conflict.Message);
        Assert.Contains(removed.Id.ToString(), conflict.Message);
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

    [Fact]
    public async Task Update_WithValidCommand_ChangesTheServiceThroughTheTrackedLookupAndCommitsOnce()
    {
        var existing = new CatalogService("Alinhamento", "Dianteiro", new Money(90m), 30);
        _repository.Add(existing);
        var handler = new UpdateCatalogServiceHandler(_repository, _unitOfWork);

        var response = await handler.HandleAsync(new(existing.Id, " Alinhamento 3D ", "Quatro rodas", 150m, 50));

        Assert.NotNull(response);
        Assert.Equal(existing.Id, response.Id);
        Assert.Equal(("Alinhamento 3D", (string?)"Quatro rodas", 150m, 50),
            (response.Name, response.Description, response.Price, response.EstimatedTimeInMinutes));
        Assert.Equal("Alinhamento 3D", existing.Name);
        Assert.Equal((1, 0), (_repository.ForUpdateLookups, _repository.ReadOnlyLookups));
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_KeepingItsOwnName_IsNotAConflict()
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        _repository.Add(existing);

        var response = await new UpdateCatalogServiceHandler(_repository, _unitOfWork)
            .HandleAsync(new(existing.Id, "Alinhamento", null, 95m, 30));

        Assert.Equal(95m, response!.Price);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_WithTheNameOfAnotherService_ThrowsConflictAndDoesNotCommit()
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        _repository.Add(existing);
        _repository.Add(new CatalogService("Balanceamento", null, new Money(80m), 20));

        await Assert.ThrowsAsync<ConflictException>(() => new UpdateCatalogServiceHandler(_repository, _unitOfWork)
            .HandleAsync(new(existing.Id, " Balanceamento ", null, 90m, 30)));

        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Update_WithUnknownId_ReturnsNullAndDoesNotCommit()
    {
        var response = await new UpdateCatalogServiceHandler(_repository, _unitOfWork)
            .HandleAsync(new(Guid.NewGuid(), "Alinhamento", null, 90m, 30));

        Assert.Null(response);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Theory]
    [InlineData("", 90, 30)]
    [InlineData("Alinhamento", 0, 30)]
    [InlineData("Alinhamento", 10.999, 30)]
    [InlineData("Alinhamento", 90, 0)]
    public async Task Update_WithInvalidCommand_ThrowsValidationAndKeepsTheService(string name, decimal price, int minutes)
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        _repository.Add(existing);

        await Assert.ThrowsAsync<ValidationException>(() => new UpdateCatalogServiceHandler(_repository, _unitOfWork)
            .HandleAsync(new(existing.Id, name, null, price, minutes)));

        Assert.Equal(("Alinhamento", 90m, 30), (existing.Name, existing.Price.Amount, existing.EstimatedTimeInMinutes));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Remove_ActiveService_DeactivatesItThroughTheTrackedLookupAndCommitsOnce()
    {
        var existing = new CatalogService("Alinhamento", "Dianteiro", new Money(90m), 30);
        _repository.Add(existing);

        var removed = await new RemoveCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(existing.Id));

        Assert.True(removed);
        Assert.False(existing.IsActive);
        // The record keeps its data, so history that references it is preserved
        Assert.Equal(("Alinhamento", 90m, 30), (existing.Name, existing.Price.Amount, existing.EstimatedTimeInMinutes));
        Assert.Single(_repository.Items);
        Assert.Equal((1, 0), (_repository.ForUpdateLookups, _repository.ReadOnlyLookups));
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Remove_WithUnknownId_ReturnsFalseAndDoesNotCommit()
    {
        var removed = await new RemoveCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(Guid.NewGuid()));

        Assert.False(removed);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Remove_AlreadyRemovedService_ReturnsFalseAndDoesNotCommit()
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        existing.Deactivate();
        _repository.Add(existing);

        var removed = await new RemoveCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(existing.Id));

        Assert.False(removed);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task RemovedService_IsNotFoundByIdAndIsLeftOutOfTheListing()
    {
        var active = new CatalogService("Alinhamento", null, new Money(90m), 30);
        var removed = new CatalogService("Balanceamento", null, new Money(80m), 20);
        removed.Deactivate();
        _repository.Add(active);
        _repository.Add(removed);

        Assert.Null(await new GetCatalogServiceByIdHandler(_repository).HandleAsync(new(removed.Id)));
        var listed = await new GetCatalogServicesHandler(_repository).HandleAsync(new());
        Assert.Equal([active.Id], listed.Select(s => s.Id));
    }

    [Fact]
    public async Task Update_OfARemovedService_ReturnsNullAndDoesNotCommit()
    {
        var removed = new CatalogService("Alinhamento", null, new Money(90m), 30);
        removed.Deactivate();
        _repository.Add(removed);

        var response = await new UpdateCatalogServiceHandler(_repository, _unitOfWork)
            .HandleAsync(new(removed.Id, "Alinhamento 3D", null, 150m, 50));

        Assert.Null(response);
        Assert.Equal("Alinhamento", removed.Name);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Reactivate_RemovedService_BringsItBackThroughTheTrackedLookupAndCommitsOnce()
    {
        var existing = new CatalogService("Alinhamento", "Dianteiro", new Money(90m), 30);
        existing.Deactivate();
        _repository.Add(existing);

        var reactivated = await new ReactivateCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(existing.Id));

        Assert.True(reactivated);
        Assert.True(existing.IsActive);
        Assert.Equal(("Alinhamento", 90m, 30), (existing.Name, existing.Price.Amount, existing.EstimatedTimeInMinutes));
        Assert.Equal((1, 0), (_repository.ForUpdateLookups, _repository.ReadOnlyLookups));
        Assert.Equal(1, _unitOfWork.Commits);
        Assert.NotNull(await new GetCatalogServiceByIdHandler(_repository).HandleAsync(new(existing.Id)));
    }

    [Fact]
    public async Task Reactivate_ActiveService_ReturnsTrueWithoutCommitting()
    {
        var existing = new CatalogService("Alinhamento", null, new Money(90m), 30);
        _repository.Add(existing);

        var reactivated = await new ReactivateCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(existing.Id));

        Assert.True(reactivated);
        Assert.True(existing.IsActive);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Reactivate_WithUnknownId_ReturnsFalseAndDoesNotCommit()
    {
        var reactivated = await new ReactivateCatalogServiceHandler(_repository, _unitOfWork).HandleAsync(new(Guid.NewGuid()));

        Assert.False(reactivated);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private sealed class FakeRepository : ICatalogServiceRepository
    {
        public List<CatalogService> Items { get; } = [];

        public void Add(CatalogService catalogService) => Items.Add(catalogService);

        public Task<IReadOnlyList<CatalogService>> GetByIdsAsync(
            IReadOnlyCollection<Guid> ids,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        // The real read-only lookup returns an untracked service whose changes are never saved,
        // so the update handler must use only the tracked one
        public int ReadOnlyLookups { get; private set; }
        public int ForUpdateLookups { get; private set; }

        public Task<bool> ExistsByNameAsync(
            string name,
            Guid? exceptId = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Any(s => s.Name == name && s.Id != exceptId));

        public Task<CatalogService?> GetByNameAsync(string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.SingleOrDefault(s => s.Name == name));

        public Task<CatalogService?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            ReadOnlyLookups++;
            return Task.FromResult(Items.SingleOrDefault(s => s.Id == id));
        }

        public Task<CatalogService?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
        {
            ForUpdateLookups++;
            return Task.FromResult(Items.SingleOrDefault(s => s.Id == id));
        }

        public Task<IReadOnlyList<CatalogService>> GetAllActiveAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CatalogService>>(Items.Where(s => s.IsActive).ToList());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }
}
