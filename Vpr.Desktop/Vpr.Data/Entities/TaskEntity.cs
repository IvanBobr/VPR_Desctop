using System;

namespace Vpr.Data.Entities
{
    public class TaskEntity
    {
        public Guid Id { get; set; }
        public Guid SubjectId { get; set; }
        public Guid TopicId { get; set; }
        public int Grade { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public string? ImageName { get; set; }
        public string Answer { get; set; } = string.Empty;
        public string? Solution { get; set; }
        public string? SolutionImageName { get; set; }
    }
}
