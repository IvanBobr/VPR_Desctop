using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Vpr.Data.Entities;

namespace Vpr.Data
{
    public static class DbSeeder
    {
        private const string MathematicsDemoVariantName = "Демо-вариант ВПР Математика";
        private const string RussianLanguageDemoVariantName = "Демо-вариант ВПР Русский язык";

        public static async Task SeedAsync(AppDbContext context, string? jsonFilePath = null)
        {
            await context.Database.MigrateAsync();

            await SeedUsersAsync(context);
            await SeedTasksFromJsonAsync(
                context,
                jsonFilePath ?? Path.Combine(AppContext.BaseDirectory, "tasks.json"));
            await EnsureDemoVariantAsync(context);
        }

        public static async Task<Guid?> EnsureDemoVariantAsync(AppDbContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var mathematicsVariantId = await EnsureDemoVariantForSubjectAsync(
                context,
                "Математика",
                MathematicsDemoVariantName);
            var russianLanguageVariantId = await EnsureDemoVariantForSubjectAsync(
                context,
                "Русский язык",
                RussianLanguageDemoVariantName);

            return mathematicsVariantId ?? russianLanguageVariantId;
        }

        private static async Task<Guid?> EnsureDemoVariantForSubjectAsync(
            AppDbContext context,
            string subjectName,
            string variantName)
        {
            var subject = await context.Subjects
                .FirstOrDefaultAsync(item => item.Name == subjectName);
            if (subject is null)
                return null;

            var existingVariant = await context.Variants
                .FirstOrDefaultAsync(variant => variant.Name == variantName);
            if (existingVariant is not null)
                return existingVariant.Id;

            var tasks = await context.Tasks
                .Where(task => task.SubjectId == subject.Id)
                .ToListAsync();

            var variant = new Variant
            {
                Id = Guid.NewGuid(),
                Name = variantName,
                SubjectId = subject.Id,
                CreateBy = "system",
                TimeLimit = 45,
                Tasks = tasks
            };

            await context.Variants.AddAsync(variant);
            await context.SaveChangesAsync();
            return variant.Id;
        }

        private static async Task SeedUsersAsync(AppDbContext context)
        {
            if (await context.Users.AnyAsync()) return;

            var users = new List<User>
            {
                new User
                {
                    Id = Guid.NewGuid(),
                    Login = "student",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                    Role = "Student",
                    DisplayName = "Иванов Иван (Ученик)"
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    Login = "teacher",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                    Role = "Teacher",
                    DisplayName = "Смирнова Елена (Учитель)"
                },
                new User
                {
                    Id = Guid.NewGuid(),
                    Login = "admin",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("123456"),
                    Role = "Admin",
                    DisplayName = "Администратор системы"
                }
            };

            await context.Users.AddRangeAsync(users);
            await context.SaveChangesAsync();
        }


        private static async Task SeedTasksFromJsonAsync(AppDbContext context, string jsonFilePath)
        {
            if (!File.Exists(jsonFilePath)) return;

            if (await context.Tasks.AnyAsync()) return;

            string jsonContent = await File.ReadAllTextAsync(jsonFilePath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var taskItems = JsonSerializer.Deserialize<List<TaskImportModel>>(jsonContent, options);
            if (taskItems == null || taskItems.Count == 0) return;

            var subjectsCache = await context.Subjects.ToDictionaryAsync(s => s.Name, StringComparer.OrdinalIgnoreCase);
            var topicsCache = await context.Topics.ToListAsync();

            foreach (var item in taskItems)
            {
                if (string.IsNullOrWhiteSpace(item.Subject) ||
                    (string.IsNullOrWhiteSpace(item.Text) && string.IsNullOrWhiteSpace(item.ImageName)))
                    continue;

                if (!subjectsCache.TryGetValue(item.Subject.Trim(), out var subject))
                {
                    subject = new Subject
                    {
                        Id = Guid.NewGuid(),
                        Name = item.Subject.Trim()
                    };
                    await context.Subjects.AddAsync(subject);
                    subjectsCache[subject.Name] = subject;
                }

                string topicName = string.IsNullOrWhiteSpace(item.Topic) ? "Общая тема" : item.Topic.Trim();
                var topic = topicsCache.Find(t => t.SubjectId == subject.Id && string.Equals(t.Name, topicName, StringComparison.OrdinalIgnoreCase));

                if (topic == null)
                {
                    topic = new Topic
                    {
                        Id = Guid.NewGuid(),
                        SubjectId = subject.Id,
                        Name = topicName
                    };
                    await context.Topics.AddAsync(topic);
                    topicsCache.Add(topic);
                }

                var taskEntity = new TaskEntity
                {
                    Id = Guid.NewGuid(),
                    SubjectId = subject.Id,
                    TopicId = topic.Id,
                    Grade = item.Grade,
                    Type = item.Type ?? "Краткий ответ",
                    Text = string.IsNullOrWhiteSpace(item.Text)
                        ? "Задание на изображении"
                        : item.Text,
                    ImageName = string.IsNullOrWhiteSpace(item.ImageName) ? null : item.ImageName.Trim(),
                    Answer = item.Answer ?? string.Empty,
                    Solution = string.IsNullOrWhiteSpace(item.Solution) ? null : item.Solution,
                    SolutionImageName = string.IsNullOrWhiteSpace(item.SolutionImageName) ? null : item.SolutionImageName.Trim()
                };

                await context.Tasks.AddAsync(taskEntity);
            }

            await context.SaveChangesAsync();
        }

        private sealed class TaskImportModel
        {
            public int Grade { get; set; }
            public string Subject { get; set; } = string.Empty;
            public string Topic { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string? Text { get; set; }
            public string? ImageName { get; set; }
            public string Answer { get; set; } = string.Empty;
            public string? Solution { get; set; }
            public string? SolutionImageName { get; set; }
        }
    }
}
