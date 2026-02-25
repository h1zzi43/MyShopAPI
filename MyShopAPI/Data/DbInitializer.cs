using Microsoft.EntityFrameworkCore;
using MyShopAPI.Models;

namespace MyShopAPI.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(ApplicationDbContext context)
        {
            await context.Database.EnsureCreatedAsync();

            // Инициализация Categories и Products (как было)
            if (!await context.Categories.AnyAsync())
            {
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
            }

            // Добавляем тестовых пользователей, если их нет
            if (!await context.Users.AnyAsync())
            {
                var users = new User[]
                {
                    new User { Name = "Иван Петров", Email = "ivan@example.com", Age = 25, CreatedAt = DateTime.UtcNow },
                    new User { Name = "Мария Сидорова", Email = "maria@example.com", Age = 30, CreatedAt = DateTime.UtcNow },
                    new User { Name = "Петр Иванов", Email = "petr@example.com", Age = 35, CreatedAt = DateTime.UtcNow },
                    new User { Name = "Анна Смирнова", Email = "anna@example.com", Age = 28, CreatedAt = DateTime.UtcNow }
                };

                await context.Users.AddRangeAsync(users);
            }

            await context.SaveChangesAsync();
        }
    }
}