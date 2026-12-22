using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Sku).IsRequired().HasMaxLength(60);
        builder.Property(x => x.PrimaryBarcode).HasMaxLength(80);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.GenericName).HasMaxLength(200);
        builder.Property(x => x.ActiveIngredient).HasMaxLength(200);
        builder.Property(x => x.Strength).HasMaxLength(80);
        builder.Property(x => x.RouteOfAdministration).HasMaxLength(80);
        builder.Property(x => x.PrescriptionClass).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.StorageConditions).HasMaxLength(200);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(100);
        builder.Property(x => x.ControlledSchedule).HasMaxLength(60);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.Property(x => x.ImagePath).HasMaxLength(400);

        builder.Property(x => x.PurchaseToBaseFactor).HasPrecision(18, 4);
        builder.Property(x => x.SaleToBaseFactor).HasPrecision(18, 4);
        builder.Property(x => x.CostPrice).HasPrecision(18, 4);
        builder.Property(x => x.RetailPrice).HasPrecision(18, 4);
        builder.Property(x => x.ReorderLevel).HasPrecision(18, 4);
        builder.Property(x => x.MaxStockLevel).HasPrecision(18, 4);
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasOne(x => x.Category).WithMany(c => c.Products).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DosageForm).WithMany().HasForeignKey(x => x.DosageFormId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Manufacturer).WithMany().HasForeignKey(x => x.ManufacturerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.BaseUnit).WithMany().HasForeignKey(x => x.BaseUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PurchaseUnit).WithMany().HasForeignKey(x => x.PurchaseUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SaleUnit).WithMany().HasForeignKey(x => x.SaleUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TaxCode).WithMany().HasForeignKey(x => x.TaxCodeId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Sku).IsUnique();
        builder.HasIndex(x => x.PrimaryBarcode);
        builder.HasIndex(x => x.Name);
        builder.HasIndex(x => x.GenericName);
    }
}
