using Dms.Web.DTOs;
using FluentValidation;

namespace Dms.Web.Validators;

public class RejectVersionRequestValidator : AbstractValidator<RejectVersionRequest>
{
    public RejectVersionRequestValidator()
    {
        RuleFor(request => request.Reason).NotEmpty().MaximumLength(500);
        RuleFor(request => request.RowVersion).MustBeRowVersion();
    }
}
