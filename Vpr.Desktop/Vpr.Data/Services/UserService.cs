using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;
using Vpr.Data.Entities;

namespace Vpr.Data.Services
{
    public class UserService : IUserService
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public UserService(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task<UserDto?> AuthenticateAsync(string login, string password)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Login == login);
            if (user == null) return null;

            bool isValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
            if (!isValid) return null;

            // ТЗ FR-35: вход в систему фиксируем в журнале аудита.
            await context.AuditLogs.AddAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                Timestamp = DateTimeOffset.UtcNow,
                UserId = user.Id,
                UserLogin = user.Login,
                Action = "Login",
                Details = $"Вход в систему, роль {user.Role}"
            });
            await context.SaveChangesAsync();

            return new UserDto(user.Id, user.Login, user.DisplayName, user.Role);
        }

        public async Task<Guid> RegisterUserAsync(string login, string password, string role, string displayName)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var existingUser = await context.Users.AnyAsync(u => u.Login == login);
            if (existingUser)
            {
                throw new InvalidOperationException("Пользователь с таким логином уже существует.");
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            var user = new User
            {
                Id = Guid.NewGuid(),
                Login = login,
                PasswordHash = passwordHash,
                Role = role,
                DisplayName = displayName
            };

            await context.Users.AddAsync(user);
            await context.SaveChangesAsync();
            return user.Id;
        }

        public async Task<string?> GetUserRoleAsync(Guid userId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            return user?.Role;
        }
    }
}
