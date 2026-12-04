using System.Security.Claims;
using AdGestionHub.Data;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Services;

/// <summary>
/// A tenant identifier is never an authorization credential. Resolve membership from
/// the authenticated account in the database, including for service-to-service calls.
/// </summary>
public sealed class TenantAccessGuard(ApplicationDbContext db, IHttpContextAccessor http)
{
    public async Task RequireMemberAsync(int shop)
    {
        var principal = http.HttpContext?.User;
        var userId = principal?.Identity?.IsAuthenticated == true
            ? principal.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        if (string.IsNullOrEmpty(userId) || shop <= 0 || !await db.Users.AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.BoutiqueId == shop && u.Boutique != null && u.Boutique.IsActive))
            throw new CommerceNotFoundException();
    }

    // The platform dashboard is the only current cross-tenant report consumer.
    // SuperAdmin is an explicitly privileged role, never a submitted tenant ID.
    public async Task RequireReportAccessAsync(int shop)
    {
        if (http.HttpContext?.User is { Identity.IsAuthenticated: true } user && user.IsInRole("SuperAdmin"))
            return;
        await RequireMemberAsync(shop);
    }
}
