using System.Security.Cryptography;

namespace Dms.Core.Services;

public static class FileHasher
{
    /// <summary>SHA-256 of the file bytes as 64 upper-case hexadecimal characters.</summary>
    public static string ComputeSha256(byte[] content) => Convert.ToHexString(SHA256.HashData(content));
}
