using System;
using System.Collections.Generic;

namespace Vpr.Data.Entities
{
    public class Variant
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public Guid SubjectId { get; set; }
        public string CreateBy { get; set; } = string.Empty;
        public int TimeLimit { get; set; }
        public bool IsPublished { get; set; } = false;

        public List<TaskEntity> Tasks { get; set; } = new List<TaskEntity>();
    }
}
