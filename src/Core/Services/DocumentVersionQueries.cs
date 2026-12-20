using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Models;
using Dms.Domain.Entities;
using Dms.Domain.Enums;

namespace Dms.Core.Services;

public static class DocumentVersionQueries
{
    /// <summary>
    /// The single place that decides who may see which version. Every read goes through it.
    /// Admin: everything. Owner: all own versions. Reviewer: everything except drafts. Others: approved only.
    /// </summary>
    public static IQueryable<DocumentVersion> VisibleTo(this IQueryable<DocumentVersion> versions, CurrentUser user)
    {
        if (user.IsAdmin)
        {
            return versions;
        }

        if (user.IsReviewer)
        {
            return versions.Where(v => v.Document.CreatedById == user.Id || v.Status != VersionStatus.Draft);
        }

        return versions.Where(v => v.Document.CreatedById == user.Id || v.Status == VersionStatus.Approved);
    }

    /// <summary>Selects the metadata columns only; the file bytes are never part of this query.</summary>
    public static IQueryable<VersionDetailsDto> SelectDetails(this IQueryable<DocumentVersion> versions, DmsDbContext db) =>
        versions.Select(v => new VersionDetailsDto(
            v.Id,
            v.DocumentId,
            v.Document.Title,
            v.VersionNumber,
            v.FileName,
            v.FileHash,
            v.FileSizeBytes,
            v.ChangeDescription,
            v.UploadedById,
            db.Users.Where(u => u.Id == v.UploadedById).Select(u => u.DisplayName).First(),
            v.UploadedAtUtc,
            v.Status,
            db.Users.Where(u => u.Id == v.ReviewedById).Select(u => u.DisplayName).FirstOrDefault(),
            v.ReviewedAtUtc,
            v.RejectionReason,
            v.RowVersion));
}
