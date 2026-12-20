namespace Dms.Core.Models;

public record UpdateDocument(string Title, Guid CategoryId, byte[] RowVersion) : IHasRowVersion;
