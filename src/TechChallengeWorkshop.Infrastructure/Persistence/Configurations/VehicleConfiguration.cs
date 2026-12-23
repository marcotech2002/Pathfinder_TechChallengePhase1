using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;
using TechChallengeWorkshop.Domain.ValueObjects;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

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
            .HasColumnName("license_plate")
            .HasMaxLength(8)
            .IsRequired();

        builder.HasIndex(vehicle => vehicle.LicensePlate)
            .IsUnique()
            .HasDatabaseName("UX_Vehicles_LicensePlate");

        builder.Property(vehicle => vehicle.Model)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(vehicle => vehicle.Manufacturer)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(vehicle => vehicle.Year)
            .IsRequired();

        builder.Property(vehicle => vehicle.RegistrationDate)
            .IsRequired();

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(vehicle => vehicle.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}