using System;
using System.Threading.Tasks;
using Vpr.Core.Models;

namespace Vpr.Core.Interfaces
{
    public interface IUserService
    {
        Task<UserDto?> AuthenticateAsync(string login, string password);
        Task<Guid> RegisterUserAsync(string login, string password, string role, string displayName);
        Task<string?> GetUserRoleAsync(Guid userId);
    }
}
