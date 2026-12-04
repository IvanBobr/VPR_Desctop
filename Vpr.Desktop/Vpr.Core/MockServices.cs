using Vpr.Core.Contracts;
using Vpr.Core.Models;

namespace Vpr.Core.Mocks;

public class MockTaskRepository : ITaskRepository
{
    private readonly Dictionary<Guid, Guid> _demoVariantIds = new();

    public Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilter filter, CancellationToken ct = default)
    {
        var tasks = new List<TaskDto>
        {
            new TaskDto(Guid.NewGuid(), Guid.Empty, Guid.Empty, 5, "short", "2 + 2 * 2 = ?", "6"),
            new TaskDto(Guid.NewGuid(), Guid.Empty, Guid.Empty, 5, "short", "x + 5 = 12. Чему равен x?", "7")
        };
        return Task.FromResult<IReadOnlyList<TaskDto>>(tasks);
    }

    public Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(CancellationToken ct = default)
    {
        var subjects = new List<SubjectDto> { new SubjectDto(Guid.NewGuid(), "Математика") };
        return Task.FromResult<IReadOnlyList<SubjectDto>>(subjects);
    }

    public Task<Guid> GetOrCreateDemoVariantAsync(Guid subjectId, CancellationToken ct = default)
    {
        if (!_demoVariantIds.TryGetValue(subjectId, out var variantId))
        {
            variantId = Guid.NewGuid();
            _demoVariantIds.Add(subjectId, variantId);
        }

        return Task.FromResult(variantId);
    }

    public Task<Guid> CreateVariantAsync(
        string name,
        Guid subjectId,
        string createdBy,
        int timeLimit,
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken ct = default)
    {
        return Task.FromResult(Guid.NewGuid());
    }

    public Task<IReadOnlyList<VariantDto>> GetCustomVariantsAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<VariantDto>>(Array.Empty<VariantDto>());
    }

    public Task<IReadOnlyList<VariantDto>> GetAllVariantsAsync(CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<VariantDto>>(Array.Empty<VariantDto>());
    }

    public Task<IReadOnlyList<TaskDto>> GetVariantTasksAsync(Guid variantId, CancellationToken ct = default)
    {
        return Task.FromResult<IReadOnlyList<TaskDto>>(Array.Empty<TaskDto>());
    }
}