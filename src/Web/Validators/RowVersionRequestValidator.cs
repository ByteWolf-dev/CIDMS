using Dms.Web.DTOs;
using FluentValidation;

namespace Dms.Web.Validators;

public class RowVersionRequestValidator : AbstractValidator<RowVersionRequest>
{
    public RowVersionRequestValidator()
    {
        RuleFor(request => request.RowVersion).MustBeRowVersion();
    }
}
