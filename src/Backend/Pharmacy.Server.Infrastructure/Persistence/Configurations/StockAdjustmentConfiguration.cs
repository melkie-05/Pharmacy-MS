using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> builder)
    {
        builder.ToTable("StockAdjustments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AdjustmentNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.AdjustmentType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Reason).IsRequired().HasMaxLength(400);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.QuantityDelta).HasPrecision(18, 4);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Batch).WithMany().HasForeignKey(x => x.BatchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.AdjustmentNumber).IsUnique();
    }
}
