using Dms.Domain.Enums;

namespace Dms.Core.Queries;

public class DocumentQuery : PageQuery
{
    public static readonly string[] SortFields = ["title", "category", "status", "updated"];

    public string? Search { get; set; }
    public Guid? CategoryId { get; set; }
    public VersionStatus? Status { get; set; }
    public string SortBy { get; set; } = "updated";
    public bool SortDescending { get; set; } = true;
}
