using Dms.Domain.Enums;

namespace Dms.Core.Dtos;

public record AuditEntryDto(
    Guid Id,
    AuditAction Action,
    string ActorName,
    DateTimeOffset OccurredAtUtc,
    int? VersionNumber,
    string? Details);
