using ChillPay.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChillPay.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.BankReferenceId).HasMaxLength(100).IsRequired();
        builder.HasIndex(t => t.BankReferenceId).IsUnique();

        builder.Property(t => t.Amount).HasColumnType("decimal(18,2)");
        builder.Property(t => t.DestinationAccount).HasMaxLength(50).IsRequired();
        builder.Property(t => t.FailureReason).HasMaxLength(500);

        builder.Property(t => t.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Optimistic concurrency token — SQL Server rowversion (timestamp) column
        // ให้ database auto-generate ค่าให้เองทุกครั้งที่ row เปลี่ยน
        builder.Property(t => t.RowVersion)
            .IsRowVersion();

        builder.HasIndex(t => t.Status); // Worker ใช้ query GetPendingAsync บ่อย
    }
}
