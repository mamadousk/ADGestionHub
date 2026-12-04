using AdGestionHub.Data;
using Microsoft.EntityFrameworkCore;

namespace AdGestionHub.Services;

public sealed record LowStockChange(string ProductName, int Quantity);

// Call only after the stock transaction has committed. No writes or emails inside the transaction.
public sealed class LowStockNotifier(ApplicationDbContext db, IEmailService emails, ILogger<LowStockNotifier> logger, TenantAccessGuard access)
{
    public async Task NotifyAsync(int shop, IReadOnlyList<LowStockChange> products)
    {
        if (products.Count == 0) return;
        try
        {
            await access.RequireMemberAsync(shop);
            var name = await db.StoreSettings.AsNoTracking().Where(s => s.BoutiqueId == shop)
                .Select(s => s.StoreName).FirstOrDefaultAsync() ?? "AdGestionHub";
            var addresses = await (from user in db.Users.AsNoTracking()
                                   join membership in db.UserRoles on user.Id equals membership.UserId
                                   join role in db.Roles on membership.RoleId equals role.Id
                                   where user.BoutiqueId == shop && user.EmailConfirmed && user.Email != null && role.NormalizedName == "ADMIN"
                                   select user.Email).Distinct().ToListAsync();
            foreach (var address in addresses)
                await emails.SendLowStockBatchAsync(address!, name, products);
        }
        catch (Exception error)
        {
            logger.LogWarning("Notification de stock non envoyée ({ErrorType}).", error.GetType().Name);
        }
    }
}
