using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Server.Infrastructure.Authentication;
using Pharmacy.Server.Infrastructure.Synchronization;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class ServerRefreshTokenConfiguration : IEntityTypeConfiguration<ServerRefreshToken>
{
    public void Configure(EntityTypeBuilder<ServerRefreshToken> builder)
    {
        builder.ToTable("ServerRefreshTokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.CreatedByIp).HasMaxLength(64);
        builder.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
        builder.Property(x => x.RevocationReason).HasMaxLength(200);

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.UserId);
    }
}

public sealed class SyncInboxEventConfiguration : IEntityTypeConfiguration<SyncInboxEvent>
{
    public void Configure(EntityTypeBuilder<SyncInboxEvent> builder)
    {
        builder.ToTable("SyncInboxEvents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EntityName).IsRequired().HasMaxLength(80);
        builder.Property(x => x.OperationType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.PayloadJson).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ConflictReason).HasMaxLength(500);

        builder.HasIndex(x => x.IdempotencyKey).IsUnique();
        builder.HasIndex(x => new { x.BranchId, x.Status });
        builder.HasIndex(x => x.ReceivedAtUtc);
    }
}
