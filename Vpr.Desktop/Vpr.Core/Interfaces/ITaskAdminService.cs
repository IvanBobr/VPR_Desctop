using System;
using System.Threading.Tasks;
using Vpr.Core.Models;

namespace Vpr.Core.Interfaces
{
    public interface ITaskAdminService
    {
        Task<Guid> CreateTaskAsync(TaskDto taskDto, Guid? performedByUserId = null);
        Task UpdateTaskAsync(TaskDto taskDto, Guid? performedByUserId = null);
        Task DeleteTaskAsync(Guid taskId, Guid? performedByUserId = null);
    }
}
