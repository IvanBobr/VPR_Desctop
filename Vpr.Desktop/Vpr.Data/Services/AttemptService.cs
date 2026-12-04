using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;
using Vpr.Data.Entities;

namespace Vpr.Data.Services
{
    public class AttemptService : IAttemptService
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public AttemptService(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task<Guid> StartAttemptAsync(Guid userId, Guid variantId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var attempt = new Attempt
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                VariantId = variantId,
                StartedAt = DateTimeOffset.UtcNow,
                FinishedAt = null,
                Score = null
            };

            await context.Attempts.AddAsync(attempt);
            await context.SaveChangesAsync();

            return attempt.Id;
        }

        public async Task SaveAnswerAsync(Guid attemptId, Guid taskId, string value, string answerText = "")
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var existingAnswer = await context.Answers
                .FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.TaskId == taskId);

            if (existingAnswer != null)
            {
                existingAnswer.Value = value;
                existingAnswer.AnswerText = answerText;
            }
            else
            {
                var answer = new Answer
                {
                    Id = Guid.NewGuid(),
                    AttemptId = attemptId,
                    TaskId = taskId,
                    Value = value,
                    AnswerText = answerText
                };
                await context.Answers.AddAsync(answer);
            }

            await context.SaveChangesAsync();
        }

        public async Task<int> FinishAttemptAsync(Guid attemptId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            var attempt = await context.Attempts.FirstOrDefaultAsync(a => a.Id == attemptId);
            if (attempt == null)
            {
                throw new InvalidOperationException("Попытка тестирования не найдена.");
            }

            var studentAnswers = await context.Answers
                .Where(a => a.AttemptId == attemptId)
                .ToListAsync();

            var taskIds = studentAnswers.Select(a => a.TaskId).ToList();

            var tasks = await context.Tasks
                .Where(t => taskIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Answer);

            int score = 0;

            foreach (var ans in studentAnswers)
            {
                if (tasks.TryGetValue(ans.TaskId, out var correctAnswer))
                {
                    if (string.Equals(ans.Value?.Trim(), correctAnswer?.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        score++;
                    }
                }
            }

            attempt.FinishedAt = DateTimeOffset.UtcNow;
            attempt.Score = score;

            await context.SaveChangesAsync();
            return score;
        }

        public async Task<IReadOnlyList<AttemptResultDto>> GetUserAttemptsAsync(Guid userId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            // Только завершённые попытки. Сортировка по дате делается в памяти:
            // SQLite не умеет ORDER BY по DateTimeOffset.
            var attempts = await context.Attempts
                .AsNoTracking()
                .Where(a => a.UserId == userId && a.Score != null)
                .ToListAsync();

            if (attempts.Count == 0)
                return Array.Empty<AttemptResultDto>();

            // Максимум баллов = число заданий, из которых состояла попытка.
            // При старте теста для каждого задания создаётся пустой ответ,
            // поэтому число ответов попытки равно числу заданий в тесте.
            var attemptIds = attempts.Select(a => a.Id).ToList();
            var answerCounts = await context.Answers
                .AsNoTracking()
                .Where(a => attemptIds.Contains(a.AttemptId))
                .GroupBy(a => a.AttemptId)
                .Select(g => new { AttemptId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AttemptId, x => x.Count);

            var variantIds = attempts.Select(a => a.VariantId).Distinct().ToList();
            var variants = await context.Variants
                .AsNoTracking()
                .Where(v => variantIds.Contains(v.Id))
                .Select(v => new { v.Id, v.Name, TaskCount = v.Tasks.Count })
                .ToDictionaryAsync(x => x.Id);

            return attempts
                .OrderByDescending(a => a.FinishedAt ?? a.StartedAt)
                .Select(a =>
                {
                    variants.TryGetValue(a.VariantId, out var variant);
                    var maxScore = answerCounts.TryGetValue(a.Id, out var answered)
                        ? answered
                        : variant?.TaskCount ?? 0;

                    return new AttemptResultDto(
                        a.FinishedAt ?? a.StartedAt,
                        a.Score!.Value,
                        maxScore,
                        variant?.Name ?? "—");
                })
                .ToList();
        }
    }
}