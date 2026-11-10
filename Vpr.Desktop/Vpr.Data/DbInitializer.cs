using Microsoft.EntityFrameworkCore;
using Vpr.Data.Entities;

namespace Vpr.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(
        AppDbContext db,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (await db.Subjects.AnyAsync(cancellationToken) ||
            await db.Tasks.AnyAsync(cancellationToken))
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var mathematicsId = Guid.NewGuid();
        var russianId = Guid.NewGuid();
        var worldAroundUsId = Guid.NewGuid();

        var arithmeticTopicId = Guid.NewGuid();
        var equationsTopicId = Guid.NewGuid();
        var spellingTopicId = Guid.NewGuid();
        var grammarTopicId = Guid.NewGuid();
        var natureTopicId = Guid.NewGuid();

        db.Subjects.AddRange(
            new Subject { Id = mathematicsId, Name = "Математика" },
            new Subject { Id = russianId, Name = "Русский язык" },
            new Subject { Id = worldAroundUsId, Name = "Окружающий мир" });

        db.Topics.AddRange(
            new Topic { Id = arithmeticTopicId, SubjectId = mathematicsId, Name = "Арифметика" },
            new Topic { Id = equationsTopicId, SubjectId = mathematicsId, Name = "Уравнения" },
            new Topic { Id = spellingTopicId, SubjectId = russianId, Name = "Орфография" },
            new Topic { Id = grammarTopicId, SubjectId = russianId, Name = "Части речи" },
            new Topic { Id = natureTopicId, SubjectId = worldAroundUsId, Name = "Природа" });

        db.Tasks.AddRange(
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = mathematicsId, TopicId = arithmeticTopicId,
                Grade = 4, Type = "short", Text = "Вычислите: 125 + 275.", Answer = "400"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = mathematicsId, TopicId = arithmeticTopicId,
                Grade = 4, Type = "short", Text = "Найдите периметр прямоугольника со сторонами 6 см и 4 см.",
                Answer = "20"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = mathematicsId, TopicId = equationsTopicId,
                Grade = 5, Type = "short", Text = "Решите уравнение: x + 18 = 43.", Answer = "25"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = mathematicsId, TopicId = arithmeticTopicId,
                Grade = 5, Type = "short", Text = "Вычислите: 72 : 8 + 6.", Answer = "15"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = mathematicsId, TopicId = equationsTopicId,
                Grade = 6, Type = "short", Text = "Решите уравнение: 3x = 27.", Answer = "9"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = russianId, TopicId = spellingTopicId,
                Grade = 4, Type = "short", Text = "Вставьте пропущенную букву: в..сна.", Answer = "е"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = russianId, TopicId = spellingTopicId,
                Grade = 4, Type = "short", Text = "Запишите слово «берёза» во множественном числе.",
                Answer = "берёзы"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = russianId, TopicId = grammarTopicId,
                Grade = 5, Type = "short", Text = "Определите часть речи слова «быстро» в предложении «Поезд быстро ехал».",
                Answer = "наречие"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = russianId, TopicId = grammarTopicId,
                Grade = 6, Type = "short", Text = "Укажите имя прилагательное: лес, зелёный, растёт.",
                Answer = "зелёный"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = worldAroundUsId, TopicId = natureTopicId,
                Grade = 4, Type = "short", Text = "Как называется процесс, при котором растения используют свет для образования питательных веществ?",
                Answer = "фотосинтез"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = worldAroundUsId, TopicId = natureTopicId,
                Grade = 5, Type = "short", Text = "Какой орган растения поглощает воду из почвы?",
                Answer = "корень"
            },
            new TaskEntity
            {
                Id = Guid.NewGuid(), SubjectId = worldAroundUsId, TopicId = natureTopicId,
                Grade = 6, Type = "short", Text = "Как называется газ, необходимый большинству живых организмов для дыхания?",
                Answer = "кислород"
            });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
