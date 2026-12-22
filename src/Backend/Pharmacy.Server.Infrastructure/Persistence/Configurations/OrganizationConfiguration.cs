using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class OrganizationConfiguration : IEntityTypeConfiguration<Organization>
{
    public void Configure(EntityTypeBuilder<Organization> builder)
    {
        builder.ToTable("Organizations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.LegalName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.TradeName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Tin).HasMaxLength(50);
        builder.Property(x => x.VatRegistrationNumber).HasMaxLength(50);
        builder.Property(x => x.PharmacyType).IsRequired().HasMaxLength(60);
        builder.Property(x => x.LicenseNumber).HasMaxLength(80);
        builder.Property(x => x.TechnicalManagerName).HasMaxLength(160);
        builder.Property(x => x.Phone).HasMaxLength(40);
        builder.Property(x => x.Email).HasMaxLength(160);
        builder.Property(x => x.Address).HasMaxLength(300);
        builder.Property(x => x.DefaultCurrency).IsRequired().HasMaxLength(10);
        builder.Property(x => x.Version).IsConcurrencyToken();
    }
}
