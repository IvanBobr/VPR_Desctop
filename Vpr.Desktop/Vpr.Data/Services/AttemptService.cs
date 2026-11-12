using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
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
    }
}
