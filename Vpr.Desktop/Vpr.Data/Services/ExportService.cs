using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;

namespace Vpr.Data.Services
{
    public class ExportService : IExportService
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public ExportService(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task<string> ExportAttemptToVprrAsync(Guid attemptId, string destinationFilePath)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var attempt = await context.Attempts.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
            {
                throw new InvalidOperationException("Попытка для экспорта не найдена.");
            }

            var user = await context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == attempt.UserId);

            var variant = await context.Variants.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == attempt.VariantId);

            var answers = await context.Answers.AsNoTracking()
                .Where(a => a.AttemptId == attemptId)
                .ToListAsync();

            var taskIds = answers.Select(a => a.TaskId).ToList();
            var tasks = await context.Tasks.AsNoTracking()
                .Where(t => taskIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id);

            var reportData = new
            {
                AttemptId = attempt.Id,
                StudentName = user?.DisplayName ?? "Неизвестный ученик",
                StudentLogin = user?.Login ?? "unknown",
                VariantName = variant?.Name ?? "Вариант ВПР",
                StartedAt = attempt.StartedAt,
                FinishedAt = attempt.FinishedAt,
                TotalScore = attempt.Score ?? 0,
                Details = answers.Select(a =>
                {
                    tasks.TryGetValue(a.TaskId, out var task);
                    bool isCorrect = task != null && string.Equals(a.Value?.Trim(), task.Answer?.Trim(), StringComparison.OrdinalIgnoreCase);

                    return new
                    {
                        TaskId = a.TaskId,
                        QuestionText = task?.Text ?? "Текст задания отсутствует",
                        QuestionImage = task?.ImageName,
                        StudentAnswer = a.Value,
                        CorrectAnswer = task?.Answer ?? "",
                        Solution = task?.Solution ?? "",
                        SolutionImage = task?.SolutionImageName,
                        IsCorrect = isCorrect
                    };
                }).ToList()
            };

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            string jsonContent = JsonSerializer.Serialize(reportData, jsonOptions);

            if (!destinationFilePath.EndsWith(".vprr", StringComparison.OrdinalIgnoreCase))
            {
                destinationFilePath += ".vprr";
            }

            if (File.Exists(destinationFilePath))
            {
                File.Delete(destinationFilePath);
            }

            using (var fileStream = new FileStream(destinationFilePath, FileMode.Create))
            using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create))
            {
                var jsonEntry = archive.CreateEntry("result.json");
                using (var entryStream = jsonEntry.Open())
                using (var writer = new StreamWriter(entryStream))
                {
                    await writer.WriteAsync(jsonContent);
                }
            }

            return destinationFilePath;
        }
    }
}
