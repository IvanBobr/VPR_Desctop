using System;
using System.Threading.Tasks;

namespace Vpr.Core.Interfaces
{
    public interface IAttemptService
    {
        Task<Guid> StartAttemptAsync(Guid userId, Guid variantId);
        Task SaveAnswerAsync(Guid attemptId, Guid taskId, string value, string answerText = "");
        Task<int> FinishAttemptAsync(Guid attemptId);
    }
}
