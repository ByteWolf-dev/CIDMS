using Dms.Domain.Enums;

namespace Dms.Core.Dtos;

public record VersionDetailsDto(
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

public record IntegrityResultDto(string StoredHash, string CalculatedHash, bool IsMatch);
