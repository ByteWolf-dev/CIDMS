using Dms.Domain.Enums;

namespace Dms.Core.Models;

public record AuditEntry(
    Guid Id,
    AuditAction Action,
    string ActorName,
    DateTimeOffset OccurredAtUtc,
    int? VersionNumber,
    string? Details);
