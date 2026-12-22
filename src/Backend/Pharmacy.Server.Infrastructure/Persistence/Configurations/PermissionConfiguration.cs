using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Module).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasIndex(x => x.Key).IsUnique();
        builder.HasIndex(x => x.Module);
    }
}
