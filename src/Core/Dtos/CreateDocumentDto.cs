using Dms.Core.Models;

namespace Dms.Core.Dtos;

public record CreateDocumentDto(string Title, Guid CategoryId, string? ChangeDescription, UploadedFile File);
