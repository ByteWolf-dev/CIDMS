namespace Dms.Core.Dtos;

public record IntegrityResultDto(string StoredHash, string CalculatedHash, bool IsMatch);
