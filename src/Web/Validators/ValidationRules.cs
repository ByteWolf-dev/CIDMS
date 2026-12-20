using FluentValidation;

namespace Dms.Web.Validators;

public static class ValidationRules
{
    /// <summary>A SQL Server rowversion always has exactly 8 bytes.</summary>
    public static IRuleBuilderOptions<T, byte[]> MustBeRowVersion<T>(this IRuleBuilder<T, byte[]> rule) =>
        rule.Must(token => token is { Length: 8 }).WithMessage("A valid concurrency token is required.");
}
