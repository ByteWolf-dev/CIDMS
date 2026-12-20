using Dms.Core.Queries;
using FluentValidation;

namespace Dms.Web.Validators;

public class DocumentQueryValidator : AbstractValidator<DocumentQuery>
{
    public DocumentQueryValidator()
    {
        Include(new PageQueryValidator());
        RuleFor(query => query.Search).MaximumLength(200);
        RuleFor(query => query.Status).IsInEnum();
        RuleFor(query => query.SortBy)
            .Must(field => DocumentQuery.SortFields.Contains(field, StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Sort by one of: {string.Join(", ", DocumentQuery.SortFields)}.");
    }
}
