using Dms.Core.Queries;
using FluentValidation;

namespace Dms.Web.Validators;

public class PageQueryValidator : AbstractValidator<PageQuery>
{
    public PageQueryValidator()
    {
        // The upper bound keeps (page - 1) * pageSize inside the int range.
        RuleFor(query => query.Page).InclusiveBetween(1, 1_000_000);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
        RuleFor(query => query.Search).MaximumLength(200);
    }
}
