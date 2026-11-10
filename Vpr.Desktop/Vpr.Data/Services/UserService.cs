using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
using Vpr.Data.Entities;

namespace Vpr.Data.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Guid?> AuthenticateAsync(string login, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Login == login);
            if (user == null) return null;

            bool isValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
            return isValid ? user.Id : null;
        }

        public async Task<Guid> RegisterUserAsync(string login, string password, string role, string displayName)
        {
            var existingUser = await _context.Users.AnyAsync(u => u.Login == login);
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

            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();
            return user.Id;
        }

        public async Task<string?> GetUserRoleAsync(Guid userId)
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            return user?.Role;
        }
    }
}
