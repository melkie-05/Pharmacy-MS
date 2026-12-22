using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class CashShiftConfiguration : IEntityTypeConfiguration<CashShift>
{
    public void Configure(EntityTypeBuilder<CashShift> builder)
    {
        builder.ToTable("CashShifts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ShiftNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.CashierName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.OpeningFloat).HasPrecision(18, 4);
        builder.Property(x => x.TotalCashSales).HasPrecision(18, 4);
        builder.Property(x => x.TotalNonCashSales).HasPrecision(18, 4);
        builder.Property(x => x.TotalCashRefunds).HasPrecision(18, 4);
        builder.Property(x => x.TotalExpenses).HasPrecision(18, 4);
        builder.Property(x => x.ExpectedCash).HasPrecision(18, 4);
        builder.Property(x => x.CountedCash).HasPrecision(18, 4);
        builder.Property(x => x.Variance).HasPrecision(18, 4);
        builder.Property(x => x.ClosingNotes).HasMaxLength(400);
        builder.HasIndex(x => x.ShiftNumber).IsUnique();
    }
}

public sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ExpenseNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(300);
        builder.Property(x => x.PaymentMethod).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.HasIndex(x => x.ExpenseNumber).IsUnique();
    }
}

public sealed class ControlledMedicineRegisterEntryConfiguration : IEntityTypeConfiguration<ControlledMedicineRegisterEntry>
{
    public void Configure(EntityTypeBuilder<ControlledMedicineRegisterEntry> builder)
    {
        builder.ToTable("ControlledMedicineRegisterEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EntryType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.ReferenceDocument).IsRequired().HasMaxLength(60);
        builder.Property(x => x.PatientOrRecipient).HasMaxLength(160);
        builder.Property(x => x.PrescriberName).HasMaxLength(160);
        builder.Property(x => x.PharmacistUsername).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Notes).HasMaxLength(400);
        builder.Property(x => x.QuantityChange).HasPrecision(18, 4);
        builder.Property(x => x.BalanceAfter).HasPrecision(18, 4);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.OccurredAtUtc);
    }
}

public sealed class AppNotificationConfiguration : IEntityTypeConfiguration<AppNotification>
{
    public void Configure(EntityTypeBuilder<AppNotification> builder)
    {
        builder.ToTable("AppNotifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Severity).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(50);
    }
}

public sealed class BackupHistoryConfiguration : IEntityTypeConfiguration<BackupHistory>
{
    public void Configure(EntityTypeBuilder<BackupHistory> builder)
    {
        builder.ToTable("BackupHistories");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.FilePath).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(400);
    }
}

public sealed class SyncOutboxEventConfiguration : IEntityTypeConfiguration<SyncOutboxEvent>
{
    public void Configure(EntityTypeBuilder<SyncOutboxEvent> builder)
    {
        builder.ToTable("SyncOutboxEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DeviceCode).IsRequired().HasMaxLength(80);
        builder.Property(x => x.AggregateType).IsRequired().HasMaxLength(80);
        builder.Property(x => x.EventType).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.LastError).HasMaxLength(500);
        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => x.Status);
    }
}
