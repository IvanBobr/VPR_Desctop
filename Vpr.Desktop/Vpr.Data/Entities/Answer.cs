using System;

namespace Vpr.Data.Entities
{
    public class Answer
    {
        public Guid Id { get; set; }
        public Guid AttemptId { get; set; }
        public Guid TaskId { get; set; }
        public string Value { get; set; } = string.Empty;
        public string AnswerText { get; set; } = string.Empty;
    }
}
