using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TechChallengeWorkshop.Domain.Entities;

namespace TechChallengeWorkshop.Infrastructure.Persistence.Configurations;

public sealed class ServiceOrderStatusChangeConfiguration : IEntityTypeConfiguration<ServiceOrderStatusChange>
{
    public void Configure(EntityTypeBuilder<ServiceOrderStatusChange> builder)
    {
        builder.ToTable("service_order_status_history");

        builder.HasKey(change => change.Id);

        builder.Property(change => change.Id)
            .ValueGeneratedNever();

        builder.Property(change => change.PreviousStatus)
            .HasConversion<int?>();

        builder.Property(change => change.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(change => change.ChangedAt)
            .HasConversion(
                changedAt => changedAt,
                changedAt => DateTime.SpecifyKind(changedAt, DateTimeKind.Utc))
            .IsRequired();

        builder.HasIndex(change => new { change.ServiceOrderId, change.ChangedAt });

        builder.HasOne<ServiceOrder>()
            .WithMany(serviceOrder => serviceOrder.StatusHistory)
            .HasForeignKey(change => change.ServiceOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(change => change.ResponsibleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
