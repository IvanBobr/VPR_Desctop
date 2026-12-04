using System;
using System.Threading.Tasks;
using Vpr.Core.Models;

namespace Vpr.Core.Interfaces
{
    public interface ITaskAdminService
    {
        Task<Guid> CreateTaskAsync(TaskDto taskDto);
        Task UpdateTaskAsync(TaskDto taskDto);
        Task DeleteTaskAsync(Guid taskId);
    }
}
