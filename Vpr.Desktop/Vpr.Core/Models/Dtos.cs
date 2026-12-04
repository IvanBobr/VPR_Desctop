namespace Vpr.Core.Models;

public record UserDto(Guid Id, string Login, string DisplayName, string Role);
public record SubjectDto(Guid Id, string Name);
public record TopicDto(Guid Id, Guid SubjectId, string Name);

public record TaskDto(
    Guid Id,
    Guid SubjectId,
    Guid TopicId,
    int Grade,
    string Type,
    string Text,
    string? Answer,
    string? ImageName = null,
    string? Solution = null,
    string? SolutionImageName = null
);


public record TaskFilter(
    Guid? SubjectId = null, Guid? TopicId = null,
    int? Grade = null, string? SearchText = null);

// Завершённая попытка для личного кабинета: дата, балл, максимум баллов и название варианта.
public record AttemptResultDto(Guid Id, DateTimeOffset Date, int Score, int MaxScore, string VariantName);

// Прогресс ученика по теме: сколько ответов дано и сколько из них верных (ТЗ FR-25).
public record TopicProgressDto(Guid TopicId, string TopicName, string SubjectName, int Correct, int Total)
{
    public int Percent => Total == 0 ? 0 : (int)Math.Round(Correct * 100.0 / Total);
}

// Вариант, созданный учителем, для списка в кабинете ученика.
public record VariantDto(Guid Id, string Name, string SubjectName, int TimeLimit, int TaskCount);