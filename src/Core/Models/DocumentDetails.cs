namespace Dms.Core.Models;

public record DocumentDetails(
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
