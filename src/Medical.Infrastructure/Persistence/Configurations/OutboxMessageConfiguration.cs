using Medical.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Medical.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        // OutboxRunner claims rows with raw SQL: keep the table and column names in step with it.
        builder.ToTable("OutboxMessages");
        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).ValueGeneratedNever();
        builder.Property(message => message.Type).HasMaxLength(OutboxMessage.MaxTypeLength);
        builder.Property(message => message.Status).HasConversion<byte>();
        builder.Property(message => message.LastError).HasMaxLength(OutboxMessage.MaxLastErrorLength);

        // Finds due messages (Pending by NotBefore) and expired leases (Processing by LockedUntil).
        builder.HasIndex(message => new { message.Status, message.NotBefore })
            .IncludeProperties(message => message.LockedUntil);
    }
}
