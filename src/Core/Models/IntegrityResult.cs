namespace Dms.Core.Models;

public record IntegrityResult(string StoredHash, string CalculatedHash, bool IsMatch);
