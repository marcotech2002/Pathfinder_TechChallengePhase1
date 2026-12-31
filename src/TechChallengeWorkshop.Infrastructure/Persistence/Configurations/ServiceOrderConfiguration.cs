using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

public sealed class ServiceOrderConfiguration : IEntityTypeConfiguration<ServiceOrder>
{
    public void Configure(EntityTypeBuilder<ServiceOrder> builder)
    {
        builder.ToTable("service_orders");

        builder.HasKey(serviceOrder => serviceOrder.Id);

        builder.Property(serviceOrder => serviceOrder.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(serviceOrder => serviceOrder.OpenedAt)
            .HasConversion(
                openedAt => openedAt,
                openedAt => DateTime.SpecifyKind(openedAt, DateTimeKind.Utc))
            .IsRequired();

        // Column "diagnostico" is TEXT in the ERD. The length limit is a domain rule
        builder.Property(serviceOrder => serviceOrder.Diagnosis)
            .HasColumnType("text");

        // The items belong to the order's aggregate: they are written only through ServiceOrder.RecordDiagnosis.
        // Cascade also deletes the items the order removes from its collections when a diagnosis is replaced
        builder.HasMany(serviceOrder => serviceOrder.Services)
            .WithOne()
            .HasForeignKey(item => item.ServiceOrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(serviceOrder => serviceOrder.Services)
            .HasField("_services")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(serviceOrder => serviceOrder.Parts)
            .WithOne()
            .HasForeignKey(item => item.ServiceOrderId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(serviceOrder => serviceOrder.Parts)
            .HasField("_parts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(serviceOrder => serviceOrder.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(serviceOrder => serviceOrder.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(serviceOrder => serviceOrder.ResponsibleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
