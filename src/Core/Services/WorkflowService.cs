using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Models;
using Dms.Core.Queries;
using Dms.Domain.Entities;
using Dms.Domain.Enums;
using Dms.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dms.Core.Services;

/// <summary>Submit, approve and reject. The allowed transitions themselves live in DocumentVersion.</summary>
public class WorkflowService(DmsDbContext db, AuditService audit, ILogger<WorkflowService> logger)
{
    public Task<PagedResult<VersionDetailsDto>> GetPendingAsync(PageQuery query, CancellationToken cancellationToken) =>
        db.DocumentVersions.AsNoTracking()
            .Where(v => v.Status == VersionStatus.PendingReview)
            .OrderBy(v => v.UploadedAtUtc)
            .ThenBy(v => v.Id)
            .SelectDetails(db)
            .ToPagedResultAsync(query, cancellationToken);

    public async Task<VersionDetailsDto> SubmitAsync(
        Guid versionId,
        byte[] rowVersion,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var version = await FindAsync(versionId, user, cancellationToken);
        if (version.UploadedById != user.Id)
        {
            throw new ForbiddenException("Only the owner can submit this version.");
        }

        version.SubmitForReview();
        return await SaveAsync(version, rowVersion, user, AuditAction.SubmittedForReview, cancellationToken);
    }

    public async Task<VersionDetailsDto> ApproveAsync(
        Guid versionId,
        byte[] rowVersion,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var version = await FindAsync(versionId, user, cancellationToken);
        version.Approve(user.Id, DateTimeOffset.UtcNow);
        return await SaveAsync(version, rowVersion, user, AuditAction.Approved, cancellationToken);
    }

    public async Task<VersionDetailsDto> RejectAsync(
        Guid versionId,
        string reason,
        byte[] rowVersion,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var version = await FindAsync(versionId, user, cancellationToken);
        version.Reject(user.Id, reason, DateTimeOffset.UtcNow);
        return await SaveAsync(version, rowVersion, user, AuditAction.Rejected, cancellationToken);
    }

    private async Task<DocumentVersion> FindAsync(Guid id, CurrentUser user, CancellationToken cancellationToken) =>
        await db.DocumentVersions.VisibleTo(user).SingleOrDefaultAsync(v => v.Id == id, cancellationToken)
        ?? throw new NotFoundException("Version was not found.");

    private async Task<VersionDetailsDto> SaveAsync(
        DocumentVersion version,
        byte[] rowVersion,
        CurrentUser user,
        AuditAction action,
        CancellationToken cancellationToken)
    {
        db.UseClientRowVersion(version, rowVersion);
        audit.Record(version.DocumentId, version.Id, user, action, version.RejectionReason);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Version {VersionId}: {Action} by {UserId}", version.Id, action, user.Id);
        return await db.DocumentVersions.Where(v => v.Id == version.Id).SelectDetails(db).SingleAsync(cancellationToken);
    }
}
