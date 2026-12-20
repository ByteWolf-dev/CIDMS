using Dms.Domain.Enums;

namespace Dms.Core.Models;

public record VersionDetails(
    Guid Id,
    Guid DocumentId,
    string DocumentTitle,
    int VersionNumber,
    string FileName,
    string FileHash,
    long FileSizeBytes,
    string? ChangeDescription,
    Guid UploadedById,
    string UploadedByName,
    DateTimeOffset UploadedAtUtc,
    VersionStatus Status,
    string? ReviewedByName,
    DateTimeOffset? ReviewedAtUtc,
    string? RejectionReason,
    byte[] RowVersion);
