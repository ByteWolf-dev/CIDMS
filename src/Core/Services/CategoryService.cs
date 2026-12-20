using Dms.Core.Data;
using Dms.Core.Models;
using Dms.Domain.Entities;
using Dms.Domain.Exceptions;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace Dms.Core.Services;

public class CategoryService(DmsDbContext db, TypeAdapterConfig mapping)
    : CrudService<Category, CategoryDto, CreateCategoryDto, UpdateCategoryDto>(db, mapping)
{
    protected override IQueryable<Category> FilterAndSort(IQueryable<Category> categories, string? search)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            categories = categories.Where(category => category.Name.Contains(search.Trim()));
        }

        return categories.OrderBy(category => category.Name).ThenBy(category => category.Id);
    }

    // The foreign key also prevents this; the check only gives a clearer message.
    protected override async Task EnsureCanDeleteAsync(Category category, CancellationToken cancellationToken)
    {
        if (await Db.Documents.AnyAsync(document => document.CategoryId == category.Id, cancellationToken))
        {
            throw new ConflictException("This category is used by documents and cannot be deleted.");
        }
    }
}
