using Dms.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dms.Core.Data.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(entry => entry.Details).HasMaxLength(1000);

        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(entry => entry.DocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(entry => entry.DocumentVersion)
            .WithMany()
            .HasForeignKey(entry => entry.DocumentVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(entry => entry.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(entry => new { entry.DocumentId, entry.OccurredAtUtc });
    }
}
