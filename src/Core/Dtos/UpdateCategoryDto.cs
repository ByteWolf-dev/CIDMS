using Dms.Core.Interfaces;

namespace Dms.Core.Dtos;

public record UpdateCategoryDto(string Name, string? Description, byte[] RowVersion) : IHasRowVersion;
