using Dms.Core.Queries;
using Microsoft.EntityFrameworkCore;

namespace Dms.Core.Data;

public static class DbContextExtensions
{
    /// <summary>
    /// Makes EF Core compare the token the client originally read, not the one just loaded:
    /// UPDATE ... WHERE Id = @id AND RowVersion = @clientToken. No matching row means a conflict.
    /// </summary>
    public static void UseClientRowVersion(this DmsDbContext db, object entity, byte[] rowVersion)
    {
        db.Entry(entity).Property("RowVersion").OriginalValue = rowVersion;
    }

    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        PageQuery page,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.Page - 1) * page.PageSize)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, totalCount, page.Page, page.PageSize);
    }
}
