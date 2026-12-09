using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToolStore.Attributes;
using ToolStore.Data;

namespace ToolStore.Controllers;

[RoleAuthorize("Покупатель")]
public class OrderHistoryController(AppDbContext context) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!int.TryParse(HttpContext.Session.GetString("UserId"), out var userId) || userId <= 0)
        {
            return RedirectToAction("Login", "Account");
        }

        var orders = await context.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .Include(order => order.OrderItems)
            .ThenInclude(item => item.Tool)
            .OrderByDescending(order => order.Date)
            .ThenByDescending(order => order.Id)
            .ToListAsync();

        return View(orders);
    }
}
