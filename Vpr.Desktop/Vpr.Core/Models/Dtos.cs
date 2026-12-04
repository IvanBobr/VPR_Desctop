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

public record AttemptResultDto(DateTimeOffset Date, int Score, int MaxScore, string VariantName);
public record VariantDto(Guid Id, string Name, string SubjectName, int TimeLimit, int TaskCount);
