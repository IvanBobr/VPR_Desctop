using System;

namespace Vpr.Data.Entities
{
    // Журнал аудита действий пользователей (ТЗ FR-35).
    public class AuditLog
    {
        public Guid Id { get; set; }
        public DateTimeOffset Timestamp { get; set; }
        public Guid? UserId { get; set; }
        public string? UserLogin { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? Details { get; set; }
    }
}
