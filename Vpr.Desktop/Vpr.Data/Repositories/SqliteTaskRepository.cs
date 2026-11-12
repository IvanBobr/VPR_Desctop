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
}
