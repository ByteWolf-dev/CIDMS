using Dms.Core.Queries;

namespace Dms.Core.Interfaces;

public interface ICrudService<TReadDto, TCreateDto, TUpdateDto>
{
    Task<PagedResult<TReadDto>> GetPageAsync(PageQuery query, CancellationToken cancellationToken);
    Task<TReadDto> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Guid> CreateAsync(TCreateDto dto, CancellationToken cancellationToken);
    Task UpdateAsync(Guid id, TUpdateDto dto, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, byte[] rowVersion, CancellationToken cancellationToken);
}
