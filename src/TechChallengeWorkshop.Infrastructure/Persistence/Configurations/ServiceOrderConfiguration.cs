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

        // Not in the ERD: issue #27 leaves the token's storage to the service order.
        // Only the SHA-256 hash is stored. Nullable for orders opened before tracking existed;
        // MySQL allows any number of NULLs in a unique index
        builder.Property(serviceOrder => serviceOrder.TrackingTokenHash)
            .HasMaxLength(ServiceOrder.TrackingTokenHashLength)
            .IsFixedLength();

        // The public lookup searches by hash, and a hash must lead to a single order
        builder.HasIndex(serviceOrder => serviceOrder.TrackingTokenHash)
            .IsUnique()
            .HasDatabaseName("UX_ServiceOrders_TrackingTokenHash");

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
