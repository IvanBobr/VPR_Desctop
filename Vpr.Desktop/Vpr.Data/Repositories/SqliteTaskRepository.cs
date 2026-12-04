using Microsoft.EntityFrameworkCore;
using Vpr.Core.Contracts;
using Vpr.Core.Models;

namespace Vpr.Data.Repositories;

public sealed class SqliteTaskRepository : ITaskRepository
{
    private readonly DbContextOptions<AppDbContext> _options;

    public SqliteTaskRepository(DbContextOptions<AppDbContext> options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(
        TaskFilter filter,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        await using var db = new AppDbContext(_options);
        var query = db.Tasks.AsNoTracking();

        if (filter.SubjectId is Guid subjectId)
            query = query.Where(task => task.SubjectId == subjectId);

        if (filter.TopicId is Guid topicId)
            query = query.Where(task => task.TopicId == topicId);

        if (filter.Grade is int grade)
            query = query.Where(task => task.Grade == grade);

        var searchText = filter.SearchText?.Trim();
        if (!string.IsNullOrEmpty(searchText))
            query = query.Where(task => task.Text.Contains(searchText));

        return await query
            .OrderBy(task => task.Grade)
            .ThenBy(task => task.Text)
            .Select(task => new TaskDto(
                task.Id,
                task.SubjectId,
                task.TopicId,
                task.Grade,
                task.Type,
                task.Text,
                task.Answer,
                task.ImageName,
                task.Solution,
                task.SolutionImageName))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(
        CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options);

        return await db.Subjects
            .AsNoTracking()
            .OrderBy(subject => subject.Name)
            .Select(subject => new SubjectDto(subject.Id, subject.Name))
            .ToListAsync(ct);
    }

    public async Task<Guid> GetOrCreateDemoVariantAsync(Guid subjectId, CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options);

        var subject = await db.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == subjectId, ct);
        if (subject is null)
            throw new InvalidOperationException($"Предмет с идентификатором {subjectId} не найден.");

        var demoVariantName = $"Демо-вариант ВПР {subject.Name}";
        var existingVariant = await db.Variants
            .AsNoTracking()
            .FirstOrDefaultAsync(
                variant => variant.SubjectId == subjectId && variant.Name == demoVariantName,
                ct);
        if (existingVariant is not null)
            return existingVariant.Id;

        var tasks = await db.Tasks
            .Where(task => task.SubjectId == subjectId)
            .ToListAsync(ct);

        var variant = new Entities.Variant
        {
            Id = Guid.NewGuid(),
            Name = demoVariantName,
            SubjectId = subjectId,
            CreateBy = "system",
            TimeLimit = 45,
            Tasks = tasks
        };

        db.Variants.Add(variant);
        await db.SaveChangesAsync(ct);
        return variant.Id;
    }

    public async Task<Guid> CreateVariantAsync(
        string name,
        Guid subjectId,
        string createdBy,
        int timeLimit,
        IReadOnlyCollection<Guid> taskIds,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(taskIds);

        var ids = taskIds.Distinct().ToList();
        if (ids.Count == 0)
            throw new ArgumentException("Вариант должен содержать хотя бы одно задание.", nameof(taskIds));

        await using var db = new AppDbContext(_options);

        var subjectExists = await db.Subjects.AnyAsync(item => item.Id == subjectId, ct);
        if (!subjectExists)
            throw new InvalidOperationException($"Предмет с идентификатором {subjectId} не найден.");

        // Берём только задания выбранного предмета: у варианта один предмет.
        var tasks = await db.Tasks
            .Where(task => task.SubjectId == subjectId && ids.Contains(task.Id))
            .ToListAsync(ct);
        if (tasks.Count != ids.Count)
            throw new InvalidOperationException("Некоторые выбранные задания не найдены или относятся к другому предмету.");

        var variant = new Entities.Variant
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            SubjectId = subjectId,
            CreateBy = createdBy,
            TimeLimit = timeLimit,
            Tasks = tasks
        };

        db.Variants.Add(variant);
        await db.SaveChangesAsync(ct);
        return variant.Id;
    }

    public async Task<IReadOnlyList<VariantDto>> GetCustomVariantsAsync(
        CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options);

        // Демо-варианты создаёт система (CreateBy = "system"), ученику показываем варианты учителей.
        var variants = await db.Variants
            .AsNoTracking()
            .Where(variant => variant.CreateBy != "system")
            .Select(variant => new
            {
                variant.Id,
                variant.Name,
                variant.SubjectId,
                variant.TimeLimit,
                TaskCount = variant.Tasks.Count
            })
            .ToListAsync(ct);

        var subjectNames = await db.Subjects
            .AsNoTracking()
            .ToDictionaryAsync(subject => subject.Id, subject => subject.Name, ct);

        return variants
            .OrderBy(variant => variant.Name)
            .Select(variant => new VariantDto(
                variant.Id,
                variant.Name,
                subjectNames.TryGetValue(variant.SubjectId, out var subjectName) ? subjectName : "—",
                variant.TimeLimit,
                variant.TaskCount))
            .ToList();
    }

    public async Task<IReadOnlyList<VariantDto>> GetAllVariantsAsync(CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options);

        var variants = await db.Variants
            .AsNoTracking()
            .Select(variant => new
            {
                variant.Id,
                variant.Name,
                variant.SubjectId,
                variant.TimeLimit,
                TaskCount = variant.Tasks.Count
            })
            .ToListAsync(ct);

        var subjectNames = await db.Subjects
            .AsNoTracking()
            .ToDictionaryAsync(subject => subject.Id, subject => subject.Name, ct);

        return variants
            .OrderBy(variant => variant.Name)
            .Select(variant => new VariantDto(
                variant.Id,
                variant.Name,
                subjectNames.TryGetValue(variant.SubjectId, out var subjectName) ? subjectName : "—",
                variant.TimeLimit,
                variant.TaskCount))
            .ToList();
    }

    public async Task<IReadOnlyList<TaskDto>> GetVariantTasksAsync(
        Guid variantId,
        CancellationToken ct = default)
    {
        await using var db = new AppDbContext(_options);

        return await db.Variants
            .AsNoTracking()
            .Where(variant => variant.Id == variantId)
            .SelectMany(variant => variant.Tasks)
            .OrderBy(task => task.Grade)
            .ThenBy(task => task.Text)
            .Select(task => new TaskDto(
                task.Id,
                task.SubjectId,
                task.TopicId,
                task.Grade,
                task.Type,
                task.Text,
                task.Answer,
                task.ImageName,
                task.Solution,
                task.SolutionImageName))
            .ToListAsync(ct);
    }
}