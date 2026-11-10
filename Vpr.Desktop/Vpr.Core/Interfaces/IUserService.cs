using System;
using System.Threading.Tasks;

namespace Vpr.Core.Interfaces
{
    public interface IUserService
    {
        Task<Guid?> AuthenticateAsync(string login, string password);
        Task<Guid> RegisterUserAsync(string login, string password, string role, string displayName);
        Task<string?> GetUserRoleAsync(Guid userId);
    }
}
