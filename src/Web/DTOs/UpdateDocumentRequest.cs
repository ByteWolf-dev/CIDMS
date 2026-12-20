namespace Dms.Web.DTOs;

public record UpdateDocumentRequest(string Title, Guid CategoryId, byte[] RowVersion);
