using Dms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dms.Core.Data.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.Property(document => document.Id).ValueGeneratedNever();
        builder.Property(document => document.Title).HasMaxLength(200);
        builder.Property(document => document.RowVersion).IsRowVersion();

        builder.HasOne(document => document.Category)
            .WithMany()
            .HasForeignKey(document => document.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(document => document.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(document => document.UpdatedAtUtc);
    }
}
