using System;

namespace Vpr.Data.Entities
{
    public class Topic
    {
        public Guid Id { get; set; }
        public Guid SubjectId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
