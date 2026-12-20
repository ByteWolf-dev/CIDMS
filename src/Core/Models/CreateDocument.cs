namespace Dms.Core.Models;

public record CreateDocument(string Title, Guid CategoryId, string? ChangeDescription, UploadedFile File);
