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

public class DocumentService(DmsDbContext db, AuditService audit, ILogger<DocumentService> logger)
{
    public Task<PagedResult<DocumentListItemDto>> GetPageAsync(
        DocumentQuery query,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var visibleVersions = db.DocumentVersions.AsNoTracking().VisibleTo(user);
        var rows = LatestVisibleVersions(user);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            rows = rows.Where(v => v.Document.Title.Contains(search)
                || visibleVersions.Any(other => other.DocumentId == v.DocumentId && other.FileName.Contains(search)));
        }

        if (query.CategoryId is not null)
        {
            rows = rows.Where(v => v.Document.CategoryId == query.CategoryId);
        }

        if (query.Status is not null)
        {
            rows = rows.Where(v => v.Status == query.Status);
        }

        return Sort(rows, query.SortBy, query.SortDescending)
            .Select(v => new DocumentListItemDto(
                v.DocumentId,
                v.Document.Title,
                v.Document.Category.Name,
                db.Users.Where(u => u.Id == v.Document.CreatedById).Select(u => u.DisplayName).First(),
                v.Document.UpdatedAtUtc,
                v.VersionNumber,
                v.FileName,
                v.Status))
            .ToPagedResultAsync(query, cancellationToken);
    }

    /// <summary>Number of accessible documents per status of their latest visible version.</summary>
    public Task<List<StatusCountDto>> GetStatusCountsAsync(CurrentUser user, CancellationToken cancellationToken) =>
        LatestVisibleVersions(user)
            .GroupBy(v => v.Status)
            .Select(group => new StatusCountDto(group.Key, group.Count()))
            .ToListAsync(cancellationToken);

    public async Task<DocumentDetailsDto> GetAsync(Guid id, CurrentUser user, CancellationToken cancellationToken)
    {
        var visibleVersions = db.DocumentVersions.VisibleTo(user);

        return await db.Documents.AsNoTracking()
            .Where(d => d.Id == id && visibleVersions.Any(v => v.DocumentId == d.Id))
            .Select(d => new DocumentDetailsDto(
                d.Id,
                d.Title,
                d.CategoryId,
                d.Category.Name,
                d.CreatedById,
                db.Users.Where(u => u.Id == d.CreatedById).Select(u => u.DisplayName).First(),
                d.CreatedAtUtc,
                d.UpdatedAtUtc,
                db.DocumentVersions
                    .Where(v => v.DocumentId == d.Id && v.Status == VersionStatus.Approved)
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => (Guid?)v.Id)
                    .FirstOrDefault(),
                d.RowVersion))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Document was not found.");
    }

    public async Task<Guid> CreateAsync(CreateDocumentDto input, CurrentUser user, CancellationToken cancellationToken)
    {
        await EnsureCategoryExistsAsync(input.CategoryId, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var document = new Document(input.Title, input.CategoryId, user.Id, now);
        var version = CreateVersion(document.Id, 1, input.File, input.ChangeDescription, user, now);

        db.Documents.Add(document);
        db.DocumentVersions.Add(version);
        audit.Record(document.Id, version.Id, user, AuditAction.DocumentUploaded, version.FileName);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Document {DocumentId} created by {UserId}", document.Id, user.Id);
        return document.Id;
    }

    public async Task UpdateAsync(
        Guid id,
        UpdateDocumentDto input,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var document = await FindOwnDocumentAsync(id, user, cancellationToken);
        await EnsureCategoryExistsAsync(input.CategoryId, cancellationToken);

        var oldTitle = document.Title;
        var categoryChanged = document.CategoryId != input.CategoryId;
        document.UpdateMetadata(input.Title, input.CategoryId, DateTimeOffset.UtcNow);
        db.UseClientRowVersion(document, input.RowVersion);

        var details = $"Title: \"{oldTitle}\" -> \"{document.Title}\"" + (categoryChanged ? "; category changed" : "");
        audit.Record(id, null, user, AuditAction.MetadataUpdated, details);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Document {DocumentId} metadata updated by {UserId}", id, user.Id);
    }

    public async Task<List<VersionDetailsDto>> GetVersionsAsync(
        Guid documentId,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var versions = await db.DocumentVersions.AsNoTracking()
            .VisibleTo(user)
            .Where(v => v.DocumentId == documentId)
            .OrderByDescending(v => v.VersionNumber)
            .SelectDetails(db)
            .ToListAsync(cancellationToken);

        // Every document has at least one version, so an empty list means missing or hidden.
        return versions.Count > 0 ? versions : throw new NotFoundException("Document was not found.");
    }

    public async Task<VersionDetailsDto> AddVersionAsync(
        Guid documentId,
        UploadedFile file,
        string changeDescription,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        await FindOwnDocumentAsync(documentId, user, cancellationToken);

        var existing = await db.DocumentVersions.AsNoTracking()
            .Where(v => v.DocumentId == documentId)
            .Select(v => new { v.VersionNumber, v.FileHash })
            .ToListAsync(cancellationToken);

        var nextNumber = existing.Max(v => v.VersionNumber) + 1;
        var version = CreateVersion(documentId, nextNumber, file, changeDescription, user, DateTimeOffset.UtcNow);

        var duplicate = existing.SingleOrDefault(v => v.FileHash == version.FileHash);
        if (duplicate is not null)
        {
            throw new ConflictException(
                $"This file is identical to version {duplicate.VersionNumber}. Upload a changed file instead.");
        }

        // Two simultaneous uploads can both pass the check above. The unique indexes reject the second one.
        db.DocumentVersions.Add(version);
        audit.Record(documentId, version.Id, user, AuditAction.VersionUploaded, version.ChangeDescription);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Version {VersionId} added to document {DocumentId}", version.Id, documentId);
        return await db.DocumentVersions.Where(v => v.Id == version.Id).SelectDetails(db).SingleAsync(cancellationToken);
    }

    public async Task<UploadedFile> GetFileAsync(Guid versionId, CurrentUser user, CancellationToken cancellationToken) =>
        await db.DocumentVersions.AsNoTracking()
            .VisibleTo(user)
            .Where(v => v.Id == versionId)
            .Select(v => new UploadedFile(v.FileName, v.File.Content))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Version was not found.");

    public async Task<IntegrityResultDto> CheckIntegrityAsync(
        Guid versionId,
        CurrentUser user,
        CancellationToken cancellationToken)
    {
        var stored = await db.DocumentVersions.AsNoTracking()
            .VisibleTo(user)
            .Where(v => v.Id == versionId)
            .Select(v => new { v.FileHash, v.File.Content })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Version was not found.");

        var calculatedHash = FileHasher.ComputeSha256(stored.Content);
        return new IntegrityResultDto(stored.FileHash, calculatedHash, stored.FileHash == calculatedHash);
    }

    /// <summary>One row per document: the newest version the user may see.</summary>
    private IQueryable<DocumentVersion> LatestVisibleVersions(CurrentUser user)
    {
        var visibleVersions = db.DocumentVersions.AsNoTracking().VisibleTo(user);
        return visibleVersions.Where(v => !visibleVersions.Any(newer =>
            newer.DocumentId == v.DocumentId && newer.VersionNumber > v.VersionNumber));
    }

    private static IQueryable<DocumentVersion> Sort(IQueryable<DocumentVersion> rows, string sortBy, bool descending)
    {
        var sorted = (sortBy.ToLowerInvariant(), descending) switch
        {
            ("title", false) => rows.OrderBy(v => v.Document.Title),
            ("title", true) => rows.OrderByDescending(v => v.Document.Title),
            ("category", false) => rows.OrderBy(v => v.Document.Category.Name),
            ("category", true) => rows.OrderByDescending(v => v.Document.Category.Name),
            ("status", false) => rows.OrderBy(v => v.Status),
            ("status", true) => rows.OrderByDescending(v => v.Status),
            (_, false) => rows.OrderBy(v => v.Document.UpdatedAtUtc),
            (_, true) => rows.OrderByDescending(v => v.Document.UpdatedAtUtc)
        };

        // Without a tie-breaker, equal values could appear on two pages.
        return sorted.ThenBy(v => v.DocumentId);
    }

    private static DocumentVersion CreateVersion(
        Guid documentId,
        int versionNumber,
        UploadedFile file,
        string? changeDescription,
        CurrentUser user,
        DateTimeOffset now) =>
        new(documentId, versionNumber, file.FileName, file.Content, FileHasher.ComputeSha256(file.Content),
            changeDescription, user.Id, now);

    private async Task<Document> FindOwnDocumentAsync(Guid id, CurrentUser user, CancellationToken cancellationToken)
    {
        var visibleVersions = db.DocumentVersions.VisibleTo(user);
        var document = await db.Documents
            .SingleOrDefaultAsync(d => d.Id == id && visibleVersions.Any(v => v.DocumentId == d.Id), cancellationToken)
            ?? throw new NotFoundException("Document was not found.");

        return document.CreatedById == user.Id
            ? document
            : throw new ForbiddenException("Only the owner can change this document.");
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(category => category.Id == categoryId, cancellationToken))
        {
            throw new InvalidInputException("categoryId", "The selected category does not exist.");
        }
    }
}
