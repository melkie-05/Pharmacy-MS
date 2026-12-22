using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(160);
        builder.Property(x => x.CustomerType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Gender).HasMaxLength(20);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.CreditLimit).HasPrecision(18, 4);
        builder.Property(x => x.CurrentCreditBalance).HasPrecision(18, 4);
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.Phone);
    }
}

public sealed class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.ToTable("Prescriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PrescriptionNumber).IsRequired().HasMaxLength(50);
        builder.Property(x => x.PrescriberName).IsRequired().HasMaxLength(160);
        builder.Property(x => x.PrescriberLicense).HasMaxLength(80);
        builder.Property(x => x.FacilityName).HasMaxLength(160);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Notes).HasMaxLength(500);
        builder.HasOne(x => x.Customer).WithMany(c => c.Prescriptions).HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PrescriptionNumber).IsUnique();
    }
}

public sealed class PrescriptionLineConfiguration : IEntityTypeConfiguration<PrescriptionLine>
{
    public void Configure(EntityTypeBuilder<PrescriptionLine> builder)
    {
        builder.ToTable("PrescriptionLines");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PrescribedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.DispensedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.Directions).HasMaxLength(300);
        builder.HasOne(x => x.Prescription).WithMany(p => p.Lines).HasForeignKey(x => x.PrescriptionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
