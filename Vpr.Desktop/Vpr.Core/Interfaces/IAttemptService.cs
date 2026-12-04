using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vpr.Core.Models;

namespace Vpr.Core.Interfaces
{
    public interface IAttemptService
    {
        Task<Guid> StartAttemptAsync(Guid userId, Guid variantId);
        Task SaveAnswerAsync(Guid attemptId, Guid taskId, string value, string answerText = "");
        Task<int> FinishAttemptAsync(Guid attemptId);

        // Завершённые попытки пользователя, новые сверху.
        Task<IReadOnlyList<AttemptResultDto>> GetUserAttemptsAsync(Guid userId);

        // Прогресс по темам: доля правильных ответов в завершённых попытках (ТЗ FR-25).
        Task<IReadOnlyList<TopicProgressDto>> GetTopicProgressAsync(Guid userId);
    }
}