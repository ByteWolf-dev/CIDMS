using Dms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dms.Core.Data.Configurations;

public class DocumentFileConfiguration : IEntityTypeConfiguration<DocumentFile>
{
    public void Configure(EntityTypeBuilder<DocumentFile> builder)
    {
        // Same table as DocumentVersion ("table splitting"): one row, but the bytes load separately.
        builder.ToTable(DocumentVersionConfiguration.TableName);
        builder.Property(file => file.Content).HasColumnName("FileContent").HasColumnType("varbinary(max)");
    }
}
