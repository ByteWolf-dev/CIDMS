namespace Dms.Core.Models;

/// <summary>An uploaded PDF without any dependency on HTTP types.</summary>
public record UploadedFile(string FileName, byte[] Content);
