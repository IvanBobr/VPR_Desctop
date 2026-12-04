using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Vpr.Core.Models;

namespace Vpr.Core.Interfaces
{
    public interface IAttemptService
    {
        Task<Guid> StartAttemptAsync(Guid userId, Guid variantId);
        Task SaveAnswerAsync(Guid attemptId, Guid taskId, string value, string answerText = "");
        Task<int> FinishAttemptAsync(Guid attemptId);
        Task<IReadOnlyList<AttemptResultDto>> GetUserAttemptsAsync(Guid userId, CancellationToken ct = default);
    }
}
