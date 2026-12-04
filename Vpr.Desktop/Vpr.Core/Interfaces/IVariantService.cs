using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Vpr.Core.Interfaces
{
    public interface IVariantService
    {
        Task<Guid> CreateDraftAsync(string name, Guid subjectId, string createdBy, int timeLimitMinutes = 45);
        Task AddTasksToVariantAsync(Guid variantId, IEnumerable<Guid> taskIds);
        Task SaveVariantTasksAsync(Guid variantId, IEnumerable<Guid> taskIds);
        Task PublishVariantAsync(Guid variantId);
        Task<string> ExportToFileAsync(Guid variantId, string destinationFilePath);
        Task<Guid> ImportFromFileAsync(string sourceFilePath);
    }
}
