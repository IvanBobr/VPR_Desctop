using Vpr.Core.Models;

namespace Vpr.Core.Contracts;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(CancellationToken ct = default);
    Task<Guid> GetOrCreateDemoVariantAsync(Guid subjectId, CancellationToken ct = default);
}