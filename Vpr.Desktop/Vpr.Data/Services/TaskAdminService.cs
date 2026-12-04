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

        public async Task<Guid> CreateTaskAsync(TaskDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await using var context = await _contextFactory.CreateDbContextAsync();

            var entity = new TaskEntity
            {
                Id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id,
                SubjectId = dto.SubjectId,
                TopicId = dto.TopicId,
                Grade = dto.Grade,
                Type = dto.Type,
                Text = dto.Text,
                Answer = dto.Answer ?? string.Empty,
                ImageName = dto.ImageName,
                Solution = dto.Solution,
                SolutionImageName = dto.SolutionImageName
            };

            await context.Tasks.AddAsync(entity);
            await context.SaveChangesAsync();
            return entity.Id;
        }

        public async Task UpdateTaskAsync(TaskDto dto)
        {
            ArgumentNullException.ThrowIfNull(dto);
            await using var context = await _contextFactory.CreateDbContextAsync();

            var entity = await context.Tasks
                .FirstOrDefaultAsync(t => t.Id == dto.Id)
                ?? throw new InvalidOperationException("Редактируемое задание не найдено.");

            entity.SubjectId = dto.SubjectId;
            entity.TopicId = dto.TopicId;
            entity.Grade = dto.Grade;
            entity.Type = dto.Type;
            entity.Text = dto.Text;
            entity.Answer = dto.Answer ?? string.Empty;
            entity.ImageName = dto.ImageName;
            entity.Solution = dto.Solution;
            entity.SolutionImageName = dto.SolutionImageName;

            await context.SaveChangesAsync();
        }

        public async Task DeleteTaskAsync(Guid taskId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var entity = await context.Tasks
                .FirstOrDefaultAsync(t => t.Id == taskId);

            if (entity == null) return;

            context.Tasks.Remove(entity);
            await context.SaveChangesAsync();
        }
    }
}
