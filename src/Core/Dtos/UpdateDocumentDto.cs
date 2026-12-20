using Dms.Core.Interfaces;

namespace Dms.Core.Dtos;

public record UpdateDocumentDto(string Title, Guid CategoryId, byte[] RowVersion) : IHasRowVersion;
