using ToolStore.Models;

namespace ToolStore.Data;

internal static class CatalogSeed
{
    internal static void Populate(AppDbContext context)
    {
        var brands = new Manufacturer[]
        {
            new() { Name = "Bosch", Country = "Германия" },
            new() { Name = "Makita", Country = "Япония" },
            new() { Name = "DeWalt", Country = "США" },
            new() { Name = "Metabo", Country = "Германия" },
            new() { Name = "Зубр", Country = "Россия" }
        };

        var areas = new ApplicationArea[]
        {
            new() { Name = "Сверление", Description = "Отверстия в дереве, металле и бетоне" },
            new() { Name = "Крепёж", Description = "Монтаж и демонтаж резьбовых соединений" },
            new() { Name = "Распил", Description = "Прямые и фигурные пропилы" },
            new() { Name = "Шлифование", Description = "Обработка и выравнивание поверхностей" },
            new() { Name = "Ручной монтаж", Description = "Сборка и слесарные работы" }
        };

        var manufacturers = brands.Select(brand =>
            context.Manufacturers.FirstOrDefault(existing => existing.Name == brand.Name) ?? brand).ToArray();
        var applicationAreas = areas.Select(area =>
            context.ApplicationAreas.FirstOrDefault(existing => existing.Name == area.Name) ?? area).ToArray();

        var tools = new Tool[]
        {
            new Tool { Name = "Ударная дрель Bosch GSB 13 RE", Price = 7490, QuantityInStock = 12, Manufacturer = manufacturers[0], ApplicationArea = applicationAreas[0] },
            new Tool { Name = "Шуруповёрт Makita DF333DWYE", Price = 11990, QuantityInStock = 9, Manufacturer = manufacturers[1], ApplicationArea = applicationAreas[1] },
            new Tool { Name = "Лобзик DeWalt DWE349", Price = 8690, QuantityInStock = 7, Manufacturer = manufacturers[2], ApplicationArea = applicationAreas[2] },
            new Tool { Name = "Шлифмашина Metabo W 850-125", Price = 6290, QuantityInStock = 14, Manufacturer = manufacturers[3], ApplicationArea = applicationAreas[3] },
            new Tool { Name = "Молоток Зубр 500 г", Price = 790, QuantityInStock = 24, Manufacturer = manufacturers[4], ApplicationArea = applicationAreas[4] }
        };

        foreach (var tool in tools)
        {
            if (!context.Tools.Any(existing => existing.Name == tool.Name))
            {
                context.Tools.Add(tool);
            }
        }
    }
}
