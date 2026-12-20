namespace Dms.Domain.Entities;

public class Category : ICrudEntity
{
    private string _name = string.Empty;

    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Name
    {
        get => _name;
        set
        {
            _name = value.Trim();
            NormalizedName = _name.ToUpperInvariant();
        }
    }

    /// <summary>Upper-case name with a unique index, so "Legal" and "legal" cannot both exist.</summary>
    public string NormalizedName { get; private set; } = string.Empty;

    public string? Description { get; set; }
    public byte[] RowVersion { get; private set; } = [];
}
