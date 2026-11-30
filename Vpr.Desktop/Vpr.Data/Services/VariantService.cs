using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using Vpr.Core.Interfaces;
using Vpr.Data.Entities;

namespace Vpr.Data.Services
{
    public class VariantService : IVariantService
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public VariantService(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task<Guid> CreateDraftAsync(string name, Guid subjectId, string createdBy, int timeLimitMinutes = 45)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var variant = new Variant
            {
                Id = Guid.NewGuid(),
                Name = name.Trim(),
                SubjectId = subjectId,
                CreateBy = createdBy,
                TimeLimit = timeLimitMinutes,
                IsPublished = false
            };

            await context.Variants.AddAsync(variant);
            await context.SaveChangesAsync();
            return variant.Id;
        }

        public async Task AddTasksToVariantAsync(Guid variantId, IEnumerable<Guid> taskIds)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var variant = await context.Variants
                .Include(v => v.Tasks)
                .FirstOrDefaultAsync(v => v.Id == variantId)
                ?? throw new InvalidOperationException("Вариант не найден.");

            var existingIds = variant.Tasks.Select(t => t.Id).ToHashSet();
            var idsToAdd = taskIds.Where(id => !existingIds.Contains(id)).Distinct().ToList();

            if (idsToAdd.Count == 0) return;

            var tasksToAdd = await context.Tasks
                .Where(t => idsToAdd.Contains(t.Id))
                .ToListAsync();

            foreach (var task in tasksToAdd)
            {
                variant.Tasks.Add(task);
            }

            await context.SaveChangesAsync();
        }

        public async Task SaveVariantTasksAsync(Guid variantId, IEnumerable<Guid> taskIds)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var variant = await context.Variants
                .Include(v => v.Tasks)
                .FirstOrDefaultAsync(v => v.Id == variantId)
                ?? throw new InvalidOperationException("Вариант не найден.");

            var distinctIds = taskIds.Distinct().ToList();
            var newTasks = await context.Tasks
                .Where(t => distinctIds.Contains(t.Id))
                .ToListAsync();

            variant.Tasks.Clear();
            foreach (var task in newTasks)
            {
                variant.Tasks.Add(task);
            }

            await context.SaveChangesAsync();
        }

        public async Task PublishVariantAsync(Guid variantId)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var variant = await context.Variants
                .Include(v => v.Tasks)
                .FirstOrDefaultAsync(v => v.Id == variantId)
                ?? throw new InvalidOperationException("Вариант не найден.");

            if (variant.Tasks.Count == 0)
                throw new InvalidOperationException("Нельзя опубликовать пустой вариант без заданий.");

            variant.IsPublished = true;
            await context.SaveChangesAsync();
        }

        public async Task<string> ExportToFileAsync(Guid variantId, string destinationFilePath)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var variant = await context.Variants
                .AsNoTracking()
                .Include(v => v.Tasks)
                .FirstOrDefaultAsync(v => v.Id == variantId)
                ?? throw new InvalidOperationException("Вариант для экспорта не найден.");

            var subject = await context.Subjects
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == variant.SubjectId);

            var package = new VariantExportPackage
            {
                Name = variant.Name,
                SubjectName = subject?.Name ?? "Общий предмет",
                TimeLimit = variant.TimeLimit,
                Tasks = variant.Tasks.Select(t => new VariantTaskExportItem
                {
                    Grade = t.Grade,
                    Type = t.Type,
                    Text = t.Text,
                    ImageName = t.ImageName,
                    Answer = t.Answer,
                    Solution = t.Solution,
                    SolutionImageName = t.SolutionImageName
                }).ToList()
            };

            var jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };

            string jsonContent = JsonSerializer.Serialize(package, jsonOptions);

            if (!destinationFilePath.EndsWith(".vpr", StringComparison.OrdinalIgnoreCase))
                destinationFilePath += ".vpr";

            if (File.Exists(destinationFilePath))
                File.Delete(destinationFilePath);

            using (var fileStream = new FileStream(destinationFilePath, FileMode.Create))
            using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("variant.json");
                using var entryStream = entry.Open();
                using var writer = new StreamWriter(entryStream);
                await writer.WriteAsync(jsonContent);
            }

            return destinationFilePath;
        }

        public async Task<Guid> ImportFromFileAsync(string sourceFilePath)
        {
            if (!File.Exists(sourceFilePath))
                throw new FileNotFoundException("Файл варианта .vpr не найден.", sourceFilePath);

            string jsonContent;
            using (var fileStream = new FileStream(sourceFilePath, FileMode.Open, FileAccess.Read))
            using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Read))
            {
                var entry = archive.GetEntry("variant.json")
                    ?? throw new InvalidDataException("Архив .vpr повреждён: отсутствует файл variant.json.");

                using var entryStream = entry.Open();
                using var reader = new StreamReader(entryStream);
                jsonContent = await reader.ReadToEndAsync();
            }

            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var package = JsonSerializer.Deserialize<VariantExportPackage>(jsonContent, options)
                ?? throw new InvalidDataException("Не удалось прочитать структуру варианта из JSON.");

            await using var context = await _contextFactory.CreateDbContextAsync();

            var subject = await context.Subjects
                .FirstOrDefaultAsync(s => s.Name.ToLower() == package.SubjectName.Trim().ToLower());

            if (subject == null)
            {
                subject = new Subject { Id = Guid.NewGuid(), Name = package.SubjectName.Trim() };
                await context.Subjects.AddAsync(subject);
            }

            var defaultTopic = await context.Topics
                .FirstOrDefaultAsync(t => t.SubjectId == subject.Id);

            if (defaultTopic == null)
            {
                defaultTopic = new Topic { Id = Guid.NewGuid(), SubjectId = subject.Id, Name = "Импортированные задания" };
                await context.Topics.AddAsync(defaultTopic);
            }

            var importedTasks = new List<TaskEntity>();
            foreach (var item in package.Tasks)
            {
                var existingTask = await context.Tasks
                    .FirstOrDefaultAsync(t => t.SubjectId == subject.Id && t.Text == item.Text && t.Answer == item.Answer);

                if (existingTask != null)
                {
                    importedTasks.Add(existingTask);
                }
                else
                {
                    var newTask = new TaskEntity
                    {
                        Id = Guid.NewGuid(),
                        SubjectId = subject.Id,
                        TopicId = defaultTopic.Id,
                        Grade = item.Grade,
                        Type = item.Type,
                        Text = item.Text,
                        ImageName = item.ImageName,
                        Answer = item.Answer,
                        Solution = item.Solution,
                        SolutionImageName = item.SolutionImageName
                    };
                    await context.Tasks.AddAsync(newTask);
                    importedTasks.Add(newTask);
                }
            }

            var variant = new Variant
            {
                Id = Guid.NewGuid(),
                Name = $"{package.Name} (Импорт)",
                SubjectId = subject.Id,
                CreateBy = "import",
                TimeLimit = package.TimeLimit > 0 ? package.TimeLimit : 45,
                IsPublished = true,
                Tasks = importedTasks
            };

            await context.Variants.AddAsync(variant);
            await context.SaveChangesAsync();
            return variant.Id;
        }

        private sealed class VariantExportPackage
        {
            public string Name { get; set; } = string.Empty;
            public string SubjectName { get; set; } = string.Empty;
            public int TimeLimit { get; set; }
            public List<VariantTaskExportItem> Tasks { get; set; } = new();
        }
        private sealed class VariantTaskExportItem
        {
            public int Grade { get; set; }
            public string Type { get; set; } = string.Empty;
            public string Text { get; set; } = string.Empty;
            public string? ImageName { get; set; }
            public string Answer { get; set; } = string.Empty;
            public string? Solution { get; set; }
            public string? SolutionImageName { get; set; }
        }
    }
}
