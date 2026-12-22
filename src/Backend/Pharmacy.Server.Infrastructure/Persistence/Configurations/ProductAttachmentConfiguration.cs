using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pharmacy.Domain.Entities;

namespace Pharmacy.Server.Infrastructure.Persistence.Configurations;

public sealed class ProductAttachmentConfiguration : IEntityTypeConfiguration<ProductAttachment>
{
    public void Configure(EntityTypeBuilder<ProductAttachment> builder)
    {
        builder.ToTable("ProductAttachments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FileName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.FilePath).IsRequired().HasMaxLength(500);
        builder.Property(x => x.DocumentType).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Notes).HasMaxLength(400);
        builder.HasOne(x => x.Product).WithMany(p => p.Attachments).HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}
