using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Session;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ToolStore.Controllers;
using ToolStore.Data;
using ToolStore.Models;

namespace ToolStore.Tests;

public class Tests
{
    [Fact]
    public async Task PlaceOrder()
    {
        await using var db = CreateDatabase();
        var tool = await AddTool(db);
        var controller = Prepare(new CartController(db), userId: 7);
        controller.Add(tool.Id);
        controller.Add(tool.Id);

        var result = await controller.Checkout("ул. Ленина, 1", "123456");

        Assert.IsType<RedirectToActionResult>(result);
        var order = await db.Orders.Include(o => o.OrderItems).SingleAsync();
        Assert.Equal(7, order.UserId);
        Assert.Equal("Оформлен", order.Status);
        Assert.Equal("ул. Ленина, 1", order.DeliveryAddress);
        var item = Assert.Single(order.OrderItems);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(tool.Id, item.ToolId);
        Assert.Equal(3, (await db.Tools.SingleAsync()).QuantityInStock);
        Assert.Null(controller.HttpContext.Session.GetString("Cart"));
    }

    [Theory]
    [InlineData(true, 5, "больше недоступен")]
    [InlineData(false, 0, "Недостаточно товара")]
    public async Task RejectUnavailableTool(bool hideTool, int stock, string message)
    {
        await using var db = CreateDatabase();
        var tool = await AddTool(db, stock);
        var controller = Prepare(new CartController(db), userId: 7);
        controller.Add(tool.Id);
        if (hideTool)
        {
            await new ToolsController(db).DeleteConfirmed(tool.Id);
        }

        var result = await controller.Checkout("ул. Ленина, 1", "123456");

        Assert.Equal("Index", Assert.IsType<RedirectToActionResult>(result).ActionName);
        Assert.Contains(message, Assert.IsType<string>(controller.TempData["Error"]));
        Assert.False(await db.Orders.AnyAsync());
        Assert.Equal(stock, (await db.Tools.SingleAsync()).QuantityInStock);
        Assert.NotNull(controller.HttpContext.Session.GetString("Cart"));
    }

    [Fact]
    public async Task CancelOrder()
    {
        await using var db = CreateDatabase();
        var tool = await AddTool(db, stock: 3);
        var order = new Order
        {
            OrderItems = [new OrderItem { ToolId = tool.Id, Quantity = 2 }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var controller = new OrdersController(db);

        await controller.ChangeStatus(order.Id, "Отменен");
        await controller.ChangeStatus(order.Id, "Отменен");

        Assert.Equal("Отменен", (await db.Orders.SingleAsync()).Status);
        Assert.Equal(5, (await db.Tools.SingleAsync()).QuantityInStock);
        Assert.Single(await db.OrderItems.ToListAsync());
    }

    [Fact]
    public async Task MyOrders()
    {
        await using var db = CreateDatabase();
        db.Orders.AddRange(new Order { UserId = 7 }, new Order { UserId = 8 });
        await db.SaveChangesAsync();
        var controller = Prepare(new OrderHistoryController(db), userId: 7);

        var result = Assert.IsType<ViewResult>(await controller.Index());

        var order = Assert.Single(Assert.IsAssignableFrom<IEnumerable<Order>>(result.Model));
        Assert.Equal(7, order.UserId);
    }

    [Fact]
    public async Task KeepUsedEntries()
    {
        await using var db = CreateDatabase();
        var tool = await AddTool(db);
        var manufacturers = Prepare(new ManufacturersController(db));
        var areas = Prepare(new ApplicationAreasController(db));

        await manufacturers.DeleteConfirmed(tool.ManufacturerId);
        await areas.DeleteConfirmed(tool.ApplicationAreaId);

        Assert.Contains("Нельзя удалить производителя",
            Assert.IsType<string>(manufacturers.TempData["DeleteError"]));
        Assert.Contains("Нельзя удалить область применения",
            Assert.IsType<string>(areas.TempData["DeleteError"]));
        Assert.True(await db.Manufacturers.AnyAsync(m => m.Id == tool.ManufacturerId));
        Assert.True(await db.ApplicationAreas.AnyAsync(a => a.Id == tool.ApplicationAreaId));
    }

    private static AppDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<Tool> AddTool(AppDbContext db, int stock = 5)
    {
        var tool = new Tool
        {
            Name = "Дрель",
            Price = 100,
            QuantityInStock = stock,
            Manufacturer = new Manufacturer { Name = "Bosch" },
            ApplicationArea = new ApplicationArea { Name = "Сверление" }
        };
        db.Tools.Add(tool);
        await db.SaveChangesAsync();
        return tool;
    }

    private static T Prepare<T>(T controller, int? userId = null) where T : Controller
    {
        var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var store = new DistributedSessionStore(cache, NullLoggerFactory.Instance);
        var http = new DefaultHttpContext
        {
            Session = store.Create("test", TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(5), () => true, true)
        };
        if (userId.HasValue)
        {
            http.Session.SetString("UserId", userId.Value.ToString());
        }

        controller.ControllerContext = new ControllerContext { HttpContext = http };
        controller.TempData = new TempDataDictionary(http, new TestTempDataProvider());
        return controller;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
