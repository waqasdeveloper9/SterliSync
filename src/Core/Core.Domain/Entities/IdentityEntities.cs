using Core.Domain.Common;
using Core.Domain.Enums;

namespace Core.Domain.Entities;

public sealed class Tenant : BaseEntity
{
    public required string Name { get; set; }
    public string PlanTier { get; set; } = "Phase0-MVP";
    public bool IsActive { get; set; } = true;
}

public sealed class User : BaseEntity
{
    public required string Email { get; set; }
    public required string FullName { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
}

public sealed class TenantMembership : TenantEntity
{
    public Guid UserId { get; set; }
    public TenantRole Role { get; set; }
}

public sealed class SecurityAuditLog : TenantEntity
{
    public Guid? ActorUserId { get; set; }
    public required string Action { get; set; }
    public string? Details { get; set; }
}
