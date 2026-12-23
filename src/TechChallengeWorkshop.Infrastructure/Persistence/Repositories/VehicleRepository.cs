using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class VehicleRepository(AppDbContext context) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        context.Vehicles.SingleOrDefaultAsync(
            vehicle => vehicle.Id == id,
            cancellationToken);

    public Task<Vehicle?> GetByLicensePlateAsync(
        string licensePlate,
        CancellationToken cancellationToken = default)
    {
        var plate = new Plate(licensePlate);

        return context.Vehicles.SingleOrDefaultAsync(
            vehicle => vehicle.LicensePlate == plate,
            cancellationToken);
    }

    public async Task<IReadOnlyList<Vehicle>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await context.Vehicles
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        Vehicle vehicle,
        CancellationToken cancellationToken = default)
    {
        await context.Vehicles.AddAsync(vehicle, cancellationToken);
    }

    public void Delete(Vehicle vehicle) =>
        context.Vehicles.Remove(vehicle);
}