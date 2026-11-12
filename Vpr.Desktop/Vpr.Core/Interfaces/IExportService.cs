using System;
using System.Threading.Tasks;

namespace Vpr.Core.Interfaces
{
    public interface IExportService
    {
        Task<string> ExportAttemptToVprrAsync(Guid attemptId, string destinationFilePath);
    }
}
