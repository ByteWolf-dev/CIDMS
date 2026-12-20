namespace Dms.Web.DTOs;

/// <summary>Multipart form for a new document.</summary>
public class UploadDocumentRequest
{
    public string Title { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string? ChangeDescription { get; set; }
    public IFormFile File { get; set; } = null!;
}

public record UpdateDocumentRequest(string Title, Guid CategoryId, byte[] RowVersion);
