using FluentValidation;

namespace Dms.Web.Validators;

/// <summary>Basic file-type and size checks. This is not malware detection.</summary>
public class PdfFileValidator : AbstractValidator<IFormFile>
{
    public const int MaxFileSizeBytes = 10 * 1024 * 1024;

    public PdfFileValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(file => file)
            .Must(file => file.Length > 0).WithMessage("The file is empty.")
            .Must(file => file.Length <= MaxFileSizeBytes).WithMessage("The file must not be larger than 10 MiB.")
            .Must(file => file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Only PDF files are allowed.")
            .Must(file => file.FileName.Length <= 255).WithMessage("The file name is too long.")
            .MustAsync(HasPdfSignatureAsync).WithMessage("The file content is not a PDF.")
            .OverridePropertyName("");
    }

    private static async Task<bool> HasPdfSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var start = new byte[5];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, cancellationToken);
        return bytesRead == start.Length && start.AsSpan().SequenceEqual("%PDF-"u8);
    }
}
