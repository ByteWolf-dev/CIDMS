using Dms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dms.Core.Data.Configurations;

public class DocumentVersionConfiguration : IEntityTypeConfiguration<DocumentVersion>
{
    public const string TableName = "DocumentVersions";
    public const string UniqueNumberIndex = "IX_DocumentVersions_DocumentId_VersionNumber";
    public const string UniqueHashIndex = "IX_DocumentVersions_DocumentId_FileHash";

    public void Configure(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable(TableName);
        builder.Property(version => version.Id).ValueGeneratedNever();
        builder.Property(version => version.FileName).HasMaxLength(255);
        builder.Property(version => version.FileHash).HasColumnType("char(64)");
        builder.Property(version => version.ChangeDescription).HasMaxLength(500);
        builder.Property(version => version.RejectionReason).HasMaxLength(500);
        builder.Property(version => version.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(version => version.RowVersion).IsRowVersion();

        builder.HasOne(version => version.Document)
            .WithMany()
            .HasForeignKey(version => version.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(version => version.File)
            .WithOne()
            .HasForeignKey<DocumentFile>(file => file.Id);
        builder.Navigation(version => version.File).IsRequired();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(version => version.UploadedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(version => version.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(version => new { version.DocumentId, version.VersionNumber })
            .IsUnique()
            .HasDatabaseName(UniqueNumberIndex);
        builder.HasIndex(version => new { version.DocumentId, version.FileHash })
            .IsUnique()
            .HasDatabaseName(UniqueHashIndex);
        builder.HasIndex(version => new { version.Status, version.UploadedAtUtc });
    }
}
