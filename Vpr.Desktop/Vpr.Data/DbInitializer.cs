using Microsoft.EntityFrameworkCore;
using Vpr.Data.Entities;

namespace Vpr.Data;

public static class DbInitializer
{
    private static readonly IReadOnlyDictionary<string, string> DefaultTaskSolutions =
        new Dictionary<string, string>
        {
            ["Вычислите: 125 + 275."] =
                "Разложим 275 на 200 и 75: 125 + 200 = 325, затем 325 + 75 = 400.",
            ["Найдите периметр прямоугольника со сторонами 6 см и 4 см."] =
                "Периметр прямоугольника равен удвоенной сумме его сторон: (6 + 4) × 2 = 20 см.",
            ["Решите уравнение: x + 18 = 43."] =
                "Вычтем 18 из обеих частей уравнения: x = 43 − 18 = 25.",
            ["Вычислите: 72 : 8 + 6."] =
                "Сначала выполняем деление: 72 : 8 = 9. Затем складываем: 9 + 6 = 15.",
            ["Решите уравнение: 3x = 27."] =
                "Разделим обе части уравнения на 3: x = 27 : 3 = 9.",
            ["Вставьте пропущенную букву: в..сна."] =
                "Проверочное слово — «вёсны»: в безударной позиции пишется буква «е». Получается слово «весна».",
            ["Запишите слово «берёза» во множественном числе."] =
                "Образуем форму множественного числа: одна берёза — несколько берёз. В ответе пишем «берёзы».",
            ["Определите часть речи слова «быстро» в предложении «Поезд быстро ехал»."] =
                "Слово «быстро» относится к глаголу «ехал» и отвечает на вопрос «как?». Это наречие.",
            ["Укажите имя прилагательное: лес, зелёный, растёт."] =
                "Имя прилагательное обозначает признак предмета и отвечает на вопрос «какой?». Этому признаку соответствует слово «зелёный».",
            ["Как называется процесс, при котором растения используют свет для образования питательных веществ?"] =
                "На свету растения из воды и углекислого газа образуют питательные органические вещества. Этот процесс называется фотосинтезом.",
            ["Какой орган растения поглощает воду из почвы?"] =
                "Воду и растворённые в ней минеральные вещества из почвы поглощает корень растения.",
            ["Как называется газ, необходимый большинству живых организмов для дыхания?"] =
                "При дыхании большинство живых организмов поглощает кислород, поэтому правильный ответ — «кислород»."
        };

    public static async Task SeedAsync(
        AppDbContext db,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (await db.Subjects.AnyAsync(cancellationToken) ||
            await db.Tasks.AnyAsync(cancellationToken))
        {
            await BackfillDefaultTaskSolutionsAsync(db, cancellationToken);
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

        ApplyDefaultTaskSolutions(db.Tasks.Local);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task BackfillDefaultTaskSolutionsAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var taskTexts = DefaultTaskSolutions.Keys.ToArray();
        var tasks = await db.Tasks
            .Where(task => taskTexts.Contains(task.Text))
            .ToListAsync(cancellationToken);

        if (ApplyDefaultTaskSolutions(tasks))
            await db.SaveChangesAsync(cancellationToken);
    }

    private static bool ApplyDefaultTaskSolutions(IEnumerable<TaskEntity> tasks)
    {
        var changed = false;
        foreach (var task in tasks)
        {
            if (string.IsNullOrWhiteSpace(task.Solution) &&
                DefaultTaskSolutions.TryGetValue(task.Text, out var solution))
            {
                task.Solution = solution;
                changed = true;
            }
        }

        return changed;
    }
}
