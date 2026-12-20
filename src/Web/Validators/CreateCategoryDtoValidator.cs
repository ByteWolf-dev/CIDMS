using Dms.Core.Models;
using FluentValidation;

namespace Dms.Web.Validators;

public class CreateCategoryDtoValidator : AbstractValidator<CreateCategoryDto>
{
    public CreateCategoryDtoValidator()
    {
        RuleFor(category => category.Name).NotEmpty().MaximumLength(100);
        RuleFor(category => category.Description).MaximumLength(500);
    }
}
