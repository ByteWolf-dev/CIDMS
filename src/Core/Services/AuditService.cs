using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Models;
using Dms.Domain.Entities;
using Dms.Domain.Enums;
using Dms.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Dms.Core.Services;

public class AuditService(DmsDbContext db)
{
    /// <summary>
    /// Only adds the entry to the shared DbContext. The calling service saves it together with the
    /// business change in one SaveChangesAsync, so both succeed or both are rolled back.
    /// </summary>
    public void Record(Guid documentId, Guid? versionId, CurrentUser actor, AuditAction action, string? details = null)
    {
        db.AuditLogs.Add(new AuditLog(documentId, versionId, actor.Id, action, details, DateTimeOffset.UtcNow));
    }

    public async Task<List<AuditEntryDto>> GetForDocumentAsync(
        Guid documentId,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var visibleVersions = db.DocumentVersions.VisibleTo(user);
        var document = await db.Documents.AsNoTracking()
            .Where(d => d.Id == documentId && visibleVersions.Any(v => v.DocumentId == d.Id))
            .Select(d => new { d.CreatedById })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Document was not found.");

        var entries = db.AuditLogs.AsNoTracking().Where(entry => entry.DocumentId == documentId);

        if (document.CreatedById != user.Id && !user.IsAdmin)
        {
            if (!user.IsReviewer)
            {
                throw new ForbiddenException("Only the owner can read the activity history of this document.");
            }

            // Reviewers see what happened to versions they may open, not the owner's drafts.
            entries = entries.Where(entry => visibleVersions.Any(v => v.Id == entry.DocumentVersionId));
        }

        return await entries
            .OrderByDescending(entry => entry.OccurredAtUtc)
            .ThenBy(entry => entry.Id)
            .Select(entry => new AuditEntryDto(
                entry.Id,
                entry.Action,
                db.Users.Where(u => u.Id == entry.ActorUserId).Select(u => u.DisplayName).First(),
                entry.OccurredAtUtc,
                entry.DocumentVersion == null ? null : entry.DocumentVersion.VersionNumber,
                entry.Details))
            .ToListAsync(cancellationToken);
    }
}
