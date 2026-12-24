using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

// Matches table "veiculo" in the ERD: placa VARCHAR(7) UK, marca VARCHAR(60),
// modelo VARCHAR(80), ano SMALLINT, id_cliente FK
public sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.ToTable("vehicles");

        builder.HasKey(vehicle => vehicle.Id);

        builder.Property(vehicle => vehicle.CustomerId)
            .IsRequired();

        builder.Property(vehicle => vehicle.LicensePlate)
            .HasConversion(
                plate => plate.Number,
                number => new Plate(number))
            .HasMaxLength(Plate.Length)
            .IsRequired();

        builder.HasIndex(vehicle => vehicle.LicensePlate)
            .IsUnique()
            .HasDatabaseName("UX_Vehicles_LicensePlate");

        builder.Property(vehicle => vehicle.Brand)
            .HasMaxLength(Vehicle.BrandMaxLength)
            .IsRequired();

        builder.Property(vehicle => vehicle.Model)
            .HasMaxLength(Vehicle.ModelMaxLength)
            .IsRequired();

        builder.Property(vehicle => vehicle.Year)
            .HasConversion<short>()
            .HasColumnType("smallint")
            .IsRequired();

        // Restrict: a customer with vehicles cannot be deleted (CustomerHasDependenciesException, HTTP 409)
        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(vehicle => vehicle.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
