using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.ToTable("Devices");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.DeviceCode).IsRequired().HasMaxLength(60);
        builder.Property(x => x.MachineName).IsRequired().HasMaxLength(120);
        builder.Property(x => x.DeviceType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Version).IsConcurrencyToken();

        builder.HasOne(x => x.Branch)
            .WithMany(b => b.Devices)
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.DeviceCode).IsUnique();
    }
}
