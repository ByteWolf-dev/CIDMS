using Dms.Domain.Enums;

namespace Dms.Core.Models;

/// <summary>One row of the document list. "Latest" means the newest version the caller may see.</summary>
public record DocumentListItem(
    Guid Id,
    string Title,
    string CategoryName,
    string OwnerName,
    DateTimeOffset UpdatedAtUtc,
    int LatestVersionNumber,
    string LatestFileName,
    VersionStatus LatestStatus);
