using Dms.Core.Data;
using Dms.Core.Interfaces;
using Dms.Core.Queries;
using Dms.Domain.Entities;
using Dms.Domain.Exceptions;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace Dms.Core.Services;

/// <summary>Standard list/get/create/update/delete for simple entities. Subclasses add their own rules.</summary>
public abstract class CrudService<TEntity, TReadDto, TCreateDto, TUpdateDto>(
    DmsDbContext db,
    TypeAdapterConfig mapping)
    : ICrudService<TReadDto, TCreateDto, TUpdateDto>
    where TEntity : class, ICrudEntity
    where TUpdateDto : IHasRowVersion
{
    protected DmsDbContext Db { get; } = db;

    /// <summary>Applies the search text and a stable sort order.</summary>
    protected abstract IQueryable<TEntity> FilterAndSort(IQueryable<TEntity> entities, string? search);

    protected virtual Task EnsureCanDeleteAsync(TEntity entity, CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task<PagedResult<TReadDto>> GetPageAsync(PageQuery query, CancellationToken cancellationToken) =>
        FilterAndSort(Db.Set<TEntity>().AsNoTracking(), query.Search)
            .ProjectToType<TReadDto>(mapping)
            .ToPagedResultAsync(query, cancellationToken);

    public async Task<TReadDto> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await FindAsync(id, cancellationToken);
        return entity.Adapt<TReadDto>(mapping);
    }

    public async Task<Guid> CreateAsync(TCreateDto dto, CancellationToken cancellationToken)
    {
        var entity = dto!.Adapt<TEntity>(mapping);
        Db.Add(entity);
        await Db.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task UpdateAsync(Guid id, TUpdateDto dto, CancellationToken cancellationToken)
    {
        var entity = await FindAsync(id, cancellationToken);
        dto.Adapt(entity, mapping);

        // Always send the UPDATE, so a stale token is detected even when no value changed.
        Db.Entry(entity).State = EntityState.Modified;
        Db.UseClientRowVersion(entity, dto.RowVersion);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var entity = await FindAsync(id, cancellationToken);
        await EnsureCanDeleteAsync(entity, cancellationToken);

        Db.UseClientRowVersion(entity, rowVersion);
        Db.Remove(entity);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task<TEntity> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await Db.Set<TEntity>().SingleOrDefaultAsync(entity => entity.Id == id, cancellationToken)
        ?? throw new NotFoundException($"{typeof(TEntity).Name} was not found.");
}
