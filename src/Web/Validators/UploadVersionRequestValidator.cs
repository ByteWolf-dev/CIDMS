using Dms.Web.DTOs;
using FluentValidation;

namespace Dms.Web.Validators;

public class UploadVersionRequestValidator : AbstractValidator<UploadVersionRequest>
{
    public UploadVersionRequestValidator()
    {
        RuleFor(request => request.ChangeDescription).NotEmpty().MaximumLength(500);
        RuleFor(request => request.File).NotNull().SetValidator(new PdfFileValidator());
    }
}
