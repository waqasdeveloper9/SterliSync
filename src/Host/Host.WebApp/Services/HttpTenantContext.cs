using Core.Contracts.Interfaces;

namespace Host.WebApp.Services;

/// <summary>
/// Resolves the active tenant scope for the current HTTP request or background context.
/// </summary>
public sealed class HttpTenantContext : ITenantContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpTenantContext(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid? CurrentTenantId
    {
        get
        {
            var header = _httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
            return Guid.TryParse(header, out var tenantId) ? tenantId : null;
        }
    }
}
