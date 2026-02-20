using Microsoft.EntityFrameworkCore;
using MyShopAPI.Models;

namespace MyShopAPI.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(ApplicationDbContext context)
        {
            await context.Database.EnsureCreatedAsync();

            if (await context.Categories.AnyAsync())
            {
                return;
            }

            var categories = new Category[]
            {
                new Category { Name = "Электроника", Description = "Электронные устройства" },
                new Category { Name = "Одежда", Description = "Мужская и женская одежда" },
                new Category { Name = "Книги", Description = "Художественная литература" },
                new Category { Name = "Спорт", Description = "Спортивные товары" }
            };

            await context.Categories.AddRangeAsync(categories);
            await context.SaveChangesAsync();

            var products = new Product[]
            {
                new Product { Name = "Смартфон", Price = 599.99m, StockQuantity = 50, CategoryId = categories[0].Id },
                new Product { Name = "Ноутбук", Price = 1299.99m, StockQuantity = 30, CategoryId = categories[0].Id },
                new Product { Name = "Футболка", Price = 19.99m, StockQuantity = 100, CategoryId = categories[1].Id },
                new Product { Name = "Джинсы", Price = 49.99m, StockQuantity = 75, CategoryId = categories[1].Id },
                new Product { Name = "C# Programming", Price = 39.99m, StockQuantity = 200, CategoryId = categories[2].Id }
            };

            await context.Products.AddRangeAsync(products);
            await context.SaveChangesAsync();
        }
    }
}