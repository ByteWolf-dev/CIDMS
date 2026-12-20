using Dms.Core.Interfaces;
using Dms.Core.Models;
using Dms.Domain.Enums;

namespace Dms.Core.Dtos;

/// <summary>One row of the document list. "Latest" means the newest version the caller may see.</summary>
public record DocumentListItemDto(
    Guid Id,
    string Title,
    string CategoryName,
    string OwnerName,
    DateTimeOffset UpdatedAtUtc,
    int LatestVersionNumber,
    string LatestFileName,
    VersionStatus LatestStatus);

public record DocumentDetailsDto(
    Guid Id,
    string Title,
    Guid CategoryId,
    string CategoryName,
    Guid OwnerId,
    string OwnerName,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    Guid? PublishedVersionId,
    byte[] RowVersion);

public record CreateDocumentDto(string Title, Guid CategoryId, string? ChangeDescription, UploadedFile File);

public record UpdateDocumentDto(string Title, Guid CategoryId, byte[] RowVersion) : IHasRowVersion;

public record StatusCountDto(VersionStatus Status, int Count);

public record AuditEntryDto(
    Guid Id,
    AuditAction Action,
    string ActorName,
    DateTimeOffset OccurredAtUtc,
    int? VersionNumber,
    string? Details);
