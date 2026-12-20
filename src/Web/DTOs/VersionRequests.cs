namespace Dms.Web.DTOs;

/// <summary>Multipart form for a new version of an existing document.</summary>
public class UploadVersionRequest
{
    public string ChangeDescription { get; set; } = string.Empty;
    public IFormFile File { get; set; } = null!;
}

public record RejectVersionRequest(string Reason, byte[] RowVersion);
