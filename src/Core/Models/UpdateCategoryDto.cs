namespace Dms.Core.Models;

public record UpdateCategoryDto(string Name, string? Description, byte[] RowVersion) : IHasRowVersion;
