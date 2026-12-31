using TechChallengeWorkshop.Application.Features.ServiceOrders.IssueTrackingToken;
using TechChallengeWorkshop.Application.Features.Tracking;
using TechChallengeWorkshop.Application.Features.Tracking.TrackServiceOrder;
using TechChallengeWorkshop.Application.Interfaces;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Application.Interfaces.Security;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.Enums;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.UnitTests.ServiceOrderUnitTests;

public class TrackingHandlersTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTrackingTokenService _tokens = new();
    private readonly Vehicle _vehicle;
    private readonly ServiceOrder _serviceOrder;
    private readonly FakeServiceOrderRepository _serviceOrders;

    public TrackingHandlersTests()
    {
        var customerId = Guid.NewGuid();
        _vehicle = new Vehicle(customerId, new Plate("ABC1234"), "Fiat", "Uno", 2010);
        _serviceOrder = new ServiceOrder(customerId, _vehicle, Guid.NewGuid());
        _serviceOrders = new FakeServiceOrderRepository(_serviceOrder, _vehicle);
    }

    [Fact]
    public async Task Issue_AssignsANewTokenReturnsItAndCommits()
    {
        var result = await new IssueTrackingTokenHandler(_serviceOrders, _tokens, _unitOfWork).HandleAsync(_serviceOrder.Id);

        Assert.Equal(_serviceOrder.Id, result!.ServiceOrderId);
        Assert.Equal("token-1", result.TrackingToken);
        Assert.Equal(FakeTrackingTokenService.HashOf("token-1"), _serviceOrder.TrackingTokenHash);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Issue_Again_ReplacesTheTokenSoTheFirstOneNoLongerTracks()
    {
        var issue = new IssueTrackingTokenHandler(_serviceOrders, _tokens, _unitOfWork);
        var first = await issue.HandleAsync(_serviceOrder.Id);
        var second = await issue.HandleAsync(_serviceOrder.Id);

        var track = TrackHandler();
        Assert.Null(await track.HandleAsync(first!.TrackingToken));
        Assert.NotNull(await track.HandleAsync(second!.TrackingToken));
    }

    [Fact]
    public async Task Issue_ForUnknownServiceOrder_ReturnsNullWithoutCommitting()
    {
        Assert.Null(await new IssueTrackingTokenHandler(_serviceOrders, _tokens, _unitOfWork).HandleAsync(Guid.NewGuid()));
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Track_WithTheOrdersToken_ReturnsOnlyTheTrackingData()
    {
        _serviceOrder.AssignTrackingToken(FakeTrackingTokenService.HashOf("valid-token"));

        var result = await TrackHandler().HandleAsync("valid-token");

        Assert.Equal(
            new TrackingResult(_serviceOrder.Id, ServiceOrderStatusEnum.Received, _serviceOrder.OpenedAt, "Fiat", "Uno"),
            result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown-token")]
    public async Task Track_WithoutAValidToken_ReturnsNull(string? token)
    {
        _serviceOrder.AssignTrackingToken(FakeTrackingTokenService.HashOf("valid-token"));

        Assert.Null(await TrackHandler().HandleAsync(token));
    }

    [Fact]
    public async Task Track_WithAnOversizedToken_ReturnsNullWithoutHashingIt()
    {
        Assert.Null(await TrackHandler().HandleAsync(new string('a', TrackServiceOrderHandler.TokenMaxLength + 1)));
        Assert.Equal(0, _tokens.Hashes);
    }

    private TrackServiceOrderHandler TrackHandler() => new(_serviceOrders, _tokens);

    // Deterministic tokens: "token-1", "token-2"... and a fake but well-formed SHA-256 hash for each
    private sealed class FakeTrackingTokenService : ITrackingTokenService
    {
        private int _issued;

        public int Hashes { get; private set; }

        public static string HashOf(string token) =>
            Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

        public TrackingToken Generate()
        {
            var token = $"token-{++_issued}";
            return new TrackingToken(token, HashOf(token));
        }

        public string Hash(string token)
        {
            Hashes++;
            return HashOf(token);
        }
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

    // Mirrors the real projection: the order found by the hash, joined with its vehicle
    private sealed class FakeServiceOrderRepository(ServiceOrder serviceOrder, Vehicle vehicle) : IServiceOrderRepository
    {
        public Task<TrackingResult?> GetTrackingByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default) =>
            Task.FromResult(serviceOrder.TrackingTokenHash == tokenHash
                ? new TrackingResult(serviceOrder.Id, serviceOrder.Status, serviceOrder.OpenedAt, vehicle.Brand, vehicle.Model)
                : null);

        public Task<ServiceOrder?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == serviceOrder.Id ? serviceOrder : null);

        public Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> ExistsByVehicleIdAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> HasOpenServiceOrderAsync(Guid vehicleId, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public void Add(ServiceOrder item) => throw new NotSupportedException();
    }

}
