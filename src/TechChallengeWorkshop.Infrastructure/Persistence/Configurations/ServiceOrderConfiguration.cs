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
