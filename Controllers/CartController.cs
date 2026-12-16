using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using ToolStore.Attributes;
using ToolStore.Data;
using ToolStore.Models;

namespace ToolStore.Controllers
{
    [RoleAuthorize]
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            return cartJson == null ? new List<CartItem>() : JsonSerializer.Deserialize<List<CartItem>>(cartJson);
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cart));
        }

        public async Task<IActionResult> Index()
        {
            var cart = GetCart();
            var tools = await _context.Tools.ToListAsync();

            var cartView = cart.Select(c => new
            {
                Tool = tools.FirstOrDefault(t => t.Id == c.ToolId),
                Quantity = c.Quantity
            }).Where(x => x.Tool != null).ToList();

            ViewBag.TotalSum = cartView.Sum(x => x.Tool.Price * x.Quantity);
            return View(cartView);
        }

        [HttpPost]
        public IActionResult Add(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ToolId == id);
            if (item != null)
            {
                item.Quantity++;
            }
            else
            {
                cart.Add(new CartItem { ToolId = id, Quantity = 1 });
            }
            SaveCart(cart);
            return RedirectToAction("Index", "Tools");
        }

        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ToolId == id);
            if (item != null)
            {
                cart.Remove(item);
            }
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(string deliveryAddress, string phone)
        {
            var cart = GetCart();
            if (cart.Count == 0) return RedirectToAction("Index");

            foreach (var item in cart)
            {
                var tool = await _context.Tools.FindAsync(item.ToolId);
                if (tool == null || tool.IsDeleted)
                {
                    TempData["Error"] = "Один из товаров в корзине больше недоступен. Удалите его, чтобы оформить заказ.";
                    return RedirectToAction(nameof(Index));
                }

                if (tool.QuantityInStock < item.Quantity)
                {
                    TempData["Error"] = $"Недостаточно товара «{tool.Name}» на складе.";
                    return RedirectToAction(nameof(Index));
                }
            }

            int userId = 1;
            var userIdStr = HttpContext.Session.GetString("UserId");
            if (int.TryParse(userIdStr, out int parsedId))
            {
                userId = parsedId;
            }

            var order = new Order
            {
                Date = DateTime.Now,
                DeliveryAddress = deliveryAddress,
                Phone = phone,
                Status = "Оформлен",
                UserId = userId
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            foreach (var item in cart)
            {
                var tool = await _context.Tools.FindAsync(item.ToolId);
                _context.OrderItems.Add(new OrderItem
                {
                    OrderId = order.Id,
                    ToolId = item.ToolId,
                    Quantity = item.Quantity
                });

                tool.QuantityInStock -= item.Quantity;
            }
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Cart");
            return RedirectToAction("Index", "Tools");
        }
    }
}