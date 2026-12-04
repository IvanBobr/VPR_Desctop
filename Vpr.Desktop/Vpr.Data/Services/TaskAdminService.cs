using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;
using Vpr.Data.Entities;

namespace Vpr.Data.Services
{
    public class TaskAdminService : ITaskAdminService
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public TaskAdminService(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task<Guid> CreateTaskAsync(TaskDto dto, Guid? performedByUserId = null)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await using var context = await _contextFactory.CreateDbContextAsync();

            var topicId = await ResolveTopicIdAsync(context, dto);

            var entity = new TaskEntity
            {
                Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                SubjectId = dto.SubjectId,
                TopicId = topicId,
                Grade = dto.Grade,
                Type = dto.Type,
                Text = dto.Text,
                Answer = dto.Answer ?? string.Empty,
                ImageName = dto.ImageName,
                Solution = dto.Solution,
                SolutionImageName = dto.SolutionImageName
            };

            await context.Tasks.AddAsync(entity);
            await WriteAuditAsync(context, performedByUserId, "CreateTask",
                $"Добавлено задание «{Shorten(entity.Text)}» (Id={entity.Id})");
            await context.SaveChangesAsync();
            return entity.Id;
        }

        public async Task UpdateTaskAsync(TaskDto dto, Guid? performedByUserId = null)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await using var context = await _contextFactory.CreateDbContextAsync();

            var entity = await context.Tasks
                .FirstOrDefaultAsync(t => t.Id == dto.Id)
                ?? throw new InvalidOperationException("Редактируемое задание не найдено.");

            entity.SubjectId = dto.SubjectId;
            entity.TopicId = await ResolveTopicIdAsync(context, dto);
            entity.Grade = dto.Grade;
            entity.Type = dto.Type;
            entity.Text = dto.Text;
            entity.Answer = dto.Answer ?? string.Empty;
            entity.ImageName = dto.ImageName;
            entity.Solution = dto.Solution;
            entity.SolutionImageName = dto.SolutionImageName;

            await WriteAuditAsync(context, performedByUserId, "UpdateTask",
                $"Изменено задание «{Shorten(entity.Text)}» (Id={entity.Id})");
            await context.SaveChangesAsync();
        }

        // Тема должна существовать (FK): берём переданную, иначе первую у предмета,
        // иначе создаём служебную «Общая тема».
        private static async Task<Guid> ResolveTopicIdAsync(AppDbContext context, TaskDto dto)
        {
            if (dto.TopicId != Guid.Empty &&
                await context.Topics.AnyAsync(topic => topic.Id == dto.TopicId))
            {
                return dto.TopicId;
            }

            var existingTopic = await context.Topics
                .FirstOrDefaultAsync(topic => topic.SubjectId == dto.SubjectId);
            if (existingTopic is not null)
                return existingTopic.Id;

            var newTopic = new Topic
            {
                Id = Guid.NewGuid(),
                SubjectId = dto.SubjectId,
                Name = "Общая тема"
            };
            await context.Topics.AddAsync(newTopic);
            return newTopic.Id;
        }

        public async Task DeleteTaskAsync(Guid taskId, Guid? performedByUserId = null)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var entity = await context.Tasks
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null) return;

            context.Tasks.Remove(entity);
            await WriteAuditAsync(context, performedByUserId, "DeleteTask",
                $"Удалено задание «{Shorten(entity.Text)}» (Id={entity.Id})");
            await context.SaveChangesAsync();
        }

        // ТЗ FR-35: пишем действия администратора в журнал аудита.
        private static async Task WriteAuditAsync(
            AppDbContext context,
            Guid? userId,
            string action,
            string details)
        {
            await context.AuditLogs.AddAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                Timestamp = DateTimeOffset.UtcNow,
                UserId = userId,
                Action = action,
                Details = details.Length <= 500 ? details : details[..500]
            });
        }

        private static string Shorten(string text) =>
            string.IsNullOrEmpty(text) ? string.Empty : (text.Length <= 80 ? text : text[..80] + "…");
    }
}
