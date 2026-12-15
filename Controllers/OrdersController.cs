using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToolStore.Attributes;
using ToolStore.Data;

namespace ToolStore.Controllers
{
    [RoleAuthorize("Менеджер", "Продавец")]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .Include(order => order.User)
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Tool)
                .OrderByDescending(order => order.Date)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        public async Task<IActionResult> ChangeStatus(int id, string newStatus)
        {
            var order = await _context.Orders
                .Include(order => order.OrderItems)
                    .ThenInclude(item => item.Tool)
                .FirstOrDefaultAsync(order => order.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status != "Оформлен" && order.Status != "Подтвержден")
            {
                return RedirectToAction(nameof(Index));
            }

            if (newStatus != "Подтвержден"
                && newStatus != "Оплачен"
                && newStatus != "Отменен")
            {
                return BadRequest("Недопустимый статус заказа.");
            }

            if (newStatus == "Отменен")
            {
                foreach (var item in order.OrderItems)
                {
                    item.Tool!.QuantityInStock += item.Quantity;
                }
            }

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}