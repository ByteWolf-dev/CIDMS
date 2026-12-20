using Dms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dms.Core.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public const string UniqueNameIndex = "IX_Categories_NormalizedName";

    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.Property(category => category.Id).ValueGeneratedNever();
        builder.Property(category => category.Name).HasMaxLength(100);
        builder.Property(category => category.NormalizedName).HasMaxLength(100);
        builder.Property(category => category.Description).HasMaxLength(500);
        builder.Property(category => category.RowVersion).IsRowVersion();

        builder.HasIndex(category => category.NormalizedName).IsUnique().HasDatabaseName(UniqueNameIndex);
    }
}
