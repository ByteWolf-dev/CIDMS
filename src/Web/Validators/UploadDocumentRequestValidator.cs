using Dms.Web.DTOs;
using FluentValidation;

namespace Dms.Web.Validators;

public class UploadDocumentRequestValidator : AbstractValidator<UploadDocumentRequest>
{
    public UploadDocumentRequestValidator()
    {
        RuleFor(request => request.Title).NotEmpty().MaximumLength(200);
        RuleFor(request => request.CategoryId).NotEmpty();
        RuleFor(request => request.ChangeDescription).MaximumLength(500);
        RuleFor(request => request.File).NotNull().SetValidator(new PdfFileValidator());
    }
}
