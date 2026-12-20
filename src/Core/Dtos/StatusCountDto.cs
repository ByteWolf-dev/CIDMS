using Dms.Domain.Enums;

namespace Dms.Core.Dtos;

public record StatusCountDto(VersionStatus Status, int Count);
