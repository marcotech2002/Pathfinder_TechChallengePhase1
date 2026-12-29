using Microsoft.EntityFrameworkCore;
using TechChallengeWorkshop.Application.Interfaces.Repositories;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;
using TechChallengeWorkshop.Infrastructure.Persistence.Context;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Repositories;

public sealed class VehicleRepository(AppDbContext context) : IVehicleRepository
{
    public Task<Vehicle?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Vehicles.SingleOrDefaultAsync(vehicle => vehicle.Id == id, cancellationToken);

    public async Task<Vehicle?> GetByIdWithLockAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var vehicles = await context.Vehicles
            .FromSql($"SELECT * FROM vehicles WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken);

        return vehicles.SingleOrDefault();
    }

    public async Task<IReadOnlyList<Vehicle>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Vehicles
            .AsNoTracking()
            .OrderBy(vehicle => vehicle.LicensePlate)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsByLicensePlateAsync(
        Plate licensePlate,
        Guid? exceptVehicleId = null,
        CancellationToken cancellationToken = default) =>
        context.Vehicles.AnyAsync(
            vehicle => vehicle.LicensePlate == licensePlate
                && (exceptVehicleId == null || vehicle.Id != exceptVehicleId),
            cancellationToken);

    public void Add(Vehicle vehicle) => context.Vehicles.Add(vehicle);

    public void Delete(Vehicle vehicle) => context.Vehicles.Remove(vehicle);
}
