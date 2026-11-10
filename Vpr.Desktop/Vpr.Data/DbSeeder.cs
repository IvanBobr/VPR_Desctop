using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Vpr.Data.Entities;

namespace Vpr.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            await context.Database.MigrateAsync();

            if (!await context.Users.AnyAsync())
            {
                var student = new User
                {
                    Id = Guid.NewGuid(),
                    Login = "student",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("12345"),
                    Role = "Student",
                    DisplayName = "Иванов Иван (Ученик)"
                };

                var teacher = new User
                {
                    Id = Guid.NewGuid(),
                    Login = "teacher",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin"),
                    Role = "Teacher",
                    DisplayName = "Смирнова Елена (Учитель)"
                };

                await context.Users.AddRangeAsync(student, teacher);
                await context.SaveChangesAsync();
            }
        }
    }
}
