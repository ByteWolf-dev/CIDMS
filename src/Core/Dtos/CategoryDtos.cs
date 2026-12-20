using Dms.Core.Interfaces;

namespace Dms.Core.Dtos;

public record CategoryDto(Guid Id, string Name, string? Description, byte[] RowVersion);

public record CreateCategoryDto(string Name, string? Description);

public record UpdateCategoryDto(string Name, string? Description, byte[] RowVersion) : IHasRowVersion;
