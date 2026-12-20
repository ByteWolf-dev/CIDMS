namespace Dms.Domain.Entities;

/// <summary>What the generic CRUD service needs to know about an entity.</summary>
public interface ICrudEntity
{
    Guid Id { get; }
    byte[] RowVersion { get; }
}
