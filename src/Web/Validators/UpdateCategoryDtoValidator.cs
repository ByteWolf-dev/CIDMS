using Dms.Core.Models;
using FluentValidation;

namespace Dms.Web.Validators;

public class UpdateCategoryDtoValidator : AbstractValidator<UpdateCategoryDto>
{
    public UpdateCategoryDtoValidator()
    {
        RuleFor(category => category.Name).NotEmpty().MaximumLength(100);
        RuleFor(category => category.Description).MaximumLength(500);
        RuleFor(category => category.RowVersion).MustBeRowVersion();
    }
}
