using Dms.Domain.Enums;

namespace Dms.Domain.Entities;

/// <summary>One entry of the activity history. Entries are only ever added.</summary>
public class AuditLog
{
    private AuditLog() { } // used by EF Core

    public AuditLog(
        Guid documentId,
        Guid? documentVersionId,
        Guid actorUserId,
        AuditAction action,
        string? details,
        DateTimeOffset nowUtc)
    {
        Id = Guid.NewGuid();
        DocumentId = documentId;
        DocumentVersionId = documentVersionId;
        ActorUserId = actorUserId;
        Action = action;
        Details = details;
        OccurredAtUtc = nowUtc;
    }

    public Guid Id { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid? DocumentVersionId { get; private set; }
    public DocumentVersion? DocumentVersion { get; private set; }
    public Guid ActorUserId { get; private set; }
    public AuditAction Action { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public string? Details { get; private set; }
}
