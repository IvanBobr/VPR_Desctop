using Vpr.Core.Models;

namespace Vpr.Core.Contracts;

public interface ITaskRepository
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(TaskFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(CancellationToken ct = default);
    Task<Guid> GetOrCreateDemoVariantAsync(Guid subjectId, CancellationToken ct = default);

    // Создаёт вариант из выбранных заданий одного предмета и возвращает его Id.
    Task<Guid> CreateVariantAsync(
        string name,
        Guid subjectId,
        string createdBy,
        int timeLimit,
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken ct = default);

    // Варианты, созданные учителями (демо-варианты системы не включаются).
    Task<IReadOnlyList<VariantDto>> GetCustomVariantsAsync(CancellationToken ct = default);

    // Все варианты из базы, включая демонстрационные (для экспорта учителем).
    Task<IReadOnlyList<VariantDto>> GetAllVariantsAsync(CancellationToken ct = default);

    // Задания конкретного варианта.
    Task<IReadOnlyList<TaskDto>> GetVariantTasksAsync(Guid variantId, CancellationToken ct = default);
}