using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RedondoMvcapp.Data;
using RedondoMvcapp.Models;
using RedondoMvcapp.Security;

namespace RedondoMvcapp.ViewComponents;

public class AdminDispatchNotificationsViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _context;

    public AdminDispatchNotificationsViewComponent(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync(string variant = "Default")
    {
        if (!User.IsInRole(AppRoles.Admin) && !User.IsInRole(AppRoles.WarehouseManager))
        {
            return Content(string.Empty);
        }

        var pendingQuery = WarehouseAccess.ApplyToDispatches(_context.Dispatches
            .AsNoTracking()
            .Include(dispatch => dispatch.StockLocation)
            .Where(dispatch => dispatch.DeliveryStatus == Dispatch.PendingStatus), UserClaimsPrincipal);

        var model = new AdminDispatchNotificationsViewModel
        {
            PendingCount = await pendingQuery.CountAsync(),
            RecentRequests = await pendingQuery
                .Include(dispatch => dispatch.Item)
                .OrderByDescending(dispatch => dispatch.DispatchDate)
                .Take(5)
                .Select(dispatch => new AdminDispatchNotificationItem
                {
                    Id = dispatch.Id,
                    CustomerReference = dispatch.CustomerReference,
                    RecipientName = dispatch.RecipientName,
                    ItemName = dispatch.Item == null ? null : dispatch.Item.Name,
                    Quantity = dispatch.Quantity,
                    DispatchDate = dispatch.DispatchDate
                })
                .ToListAsync()
        };

        return View(variant, model);
    }
}
