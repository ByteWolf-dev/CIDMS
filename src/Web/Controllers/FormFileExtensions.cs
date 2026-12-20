using Dms.Core.Models;

namespace Dms.Web.Controllers;

public static class FormFileExtensions
{
    /// <summary>Reads the HTTP upload into a plain object, so Core does not depend on IFormFile.</summary>
    public static async Task<UploadedFile> ToUploadedFileAsync(this IFormFile file, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, cancellationToken);
        return new UploadedFile(GetSafeName(file.FileName), buffer.ToArray());
    }

    // The name is only shown to users and never used as a path. Some browsers send a full client path.
    private static string GetSafeName(string fileName)
    {
        var name = fileName[(fileName.LastIndexOfAny(['/', '\\']) + 1)..];
        return new string(name.Where(character => !char.IsControl(character)).ToArray());
    }
}
