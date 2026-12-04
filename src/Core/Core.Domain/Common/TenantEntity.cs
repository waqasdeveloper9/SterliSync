namespace Core.Domain.Common;

/// <summary>
/// Base marker interface for tenant-scoped entities enforced by global query filters.
/// </summary>
public interface ITenantScoped
{
    Guid TenantId { get; }
}

/// <summary>
/// Base entity with deterministic identity and creation timestamp.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Base entity isolated strictly to a single customer tenant.
/// </summary>
public abstract class TenantEntity : BaseEntity, ITenantScoped
{
    public Guid TenantId { get; set; }
}
