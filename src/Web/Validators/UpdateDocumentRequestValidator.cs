using Dms.Web.DTOs;
using FluentValidation;

namespace Dms.Web.Validators;

public class UpdateDocumentRequestValidator : AbstractValidator<UpdateDocumentRequest>
{
    public UpdateDocumentRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.RowVersion).MustBeRowVersion();
    }
}
