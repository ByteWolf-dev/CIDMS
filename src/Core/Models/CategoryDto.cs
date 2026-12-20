namespace Dms.Core.Models;

public record CategoryDto(Guid Id, string Name, string? Description, byte[] RowVersion);
