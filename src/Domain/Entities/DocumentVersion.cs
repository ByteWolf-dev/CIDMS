using Dms.Domain.Enums;
using Dms.Domain.Exceptions;

namespace Dms.Domain.Entities;

/// <summary>One uploaded PDF and its approval state: Draft -> PendingReview -> Approved or Rejected.</summary>
public class DocumentVersion
{
    private DocumentVersion() { } // used by EF Core

    public DocumentVersion(
        Guid documentId,
        int versionNumber,
        string fileName,
        byte[] content,
        string fileHash,
        string? changeDescription,
        Guid uploadedById,
        DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        DocumentId = documentId;
        VersionNumber = versionNumber;
        FileName = fileName;
        File = new DocumentFile(Id, content);
        FileHash = fileHash;
        FileSizeBytes = content.Length;
        ChangeDescription = changeDescription?.Trim();
        UploadedById = uploadedById;
        UploadedAtUtc = nowUtc;
        Status = VersionStatus.Draft;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public Document Document { get; private set; } = null!;
    public int VersionNumber { get; private set; }
    public string FileName { get; private set; } = string.Empty;
    public DocumentFile File { get; private set; } = null!;
    public string FileHash { get; private set; } = string.Empty;
    public long FileSizeBytes { get; private set; }
    public string? ChangeDescription { get; private set; }
    public Guid UploadedById { get; private set; }
    public DateTimeOffset UploadedAtUtc { get; private set; }
    public VersionStatus Status { get; private set; }
    public Guid? ReviewedById { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public string? RejectionReason { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void SubmitForReview()
    {
        if (Status != VersionStatus.Draft)
        {
            throw new ConflictException($"Only a draft can be submitted. This version is {Status}.");
        }

        Status = VersionStatus.PendingReview;
    }

    public void Approve(Guid reviewerId, DateTimeOffset nowUtc)
    {
        EnsureCanBeReviewedBy(reviewerId);

        Status = VersionStatus.Approved;
        ReviewedById = reviewerId;
        ReviewedAtUtc = nowUtc;
    }

    public void Reject(Guid reviewerId, string reason, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidInputException("reason", "A rejection needs a reason.");
        }

        EnsureCanBeReviewedBy(reviewerId);

        Status = VersionStatus.Rejected;
        ReviewedById = reviewerId;
        ReviewedAtUtc = nowUtc;
        RejectionReason = reason.Trim();
    }

    private void EnsureCanBeReviewedBy(Guid reviewerId)
    {
        if (reviewerId == UploadedById)
        {
            throw new ForbiddenException("You cannot review a version you uploaded yourself.");
        }

        if (Status != VersionStatus.PendingReview)
        {
            throw new ConflictException($"Only a pending version can be reviewed. This version is {Status}.");
        }
    }
}
