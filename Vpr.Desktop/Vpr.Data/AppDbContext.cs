using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using Vpr.Data.Entities;

namespace Vpr.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Topic> Topics { get; set; }
        public DbSet<TaskEntity> Tasks { get; set; }
        public DbSet<Variant> Variants { get; set; }
        public DbSet<Attempt> Attempts { get; set; }
        public DbSet<Answer> Answers { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        // Добавили пустой конструктор для инструментов миграции EF Core
        public AppDbContext()
        {
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Этот метод автоматически настроит SQLite, если параметры не переданы извне
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // База данных создастся прямо в папке с запущенной программой под именем vpr.db
                optionsBuilder.UseSqlite("Data Source=vpr.db");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Настройка связи многие-ко-многим для тренировочных вариантов и заданий
            modelBuilder.Entity<Variant>()
                .HasMany(v => v.Tasks)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "VariantTasks",
                    j => j.HasOne<TaskEntity>().WithMany().HasForeignKey("TaskId"),
                    j => j.HasOne<Variant>().WithMany().HasForeignKey("VariantId")
                );

            // Журнал аудита (ТЗ FR-35).
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.Property(log => log.Action).HasMaxLength(64).IsRequired();
                entity.Property(log => log.UserLogin).HasMaxLength(64);
                entity.Property(log => log.Details).HasMaxLength(512);
                entity.HasIndex(log => log.Timestamp);
            });
        }
    }
}
