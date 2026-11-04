using System;

namespace Vpr.Data.Entities
{
    public class Attempt
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid VariantId { get; set; }
        public DateTimeOffset StartedAt { get; set; }
        public DateTimeOffset? FinishedAt { get; set; }
        public int? Score { get; set; }
    }
}
