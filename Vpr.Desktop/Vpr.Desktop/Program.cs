using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Vpr.Core.Contracts;
using Vpr.Core.Interfaces;
using Vpr.Data;
using Vpr.Data.Repositories;
using Vpr.Data.Services;

namespace Vpr.Desktop;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Создаем папку для БД в AppData
        var dataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Vpr.Desktop");
        Directory.CreateDirectory(dataDirectory);

        var connectionString = $"Data Source={Path.Combine(dataDirectory, "vpr.db")}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connectionString)
            .Options;

        IDbContextFactory<AppDbContext> contextFactory = new PooledDbContextFactory<AppDbContext>(options);

        // Применяем миграции и заполняем демонстрационные данные.
        using (var db = contextFactory.CreateDbContext())
        {
            DbSeeder.SeedAsync(db).GetAwaiter().GetResult();
            DbInitializer.SeedAsync(db).GetAwaiter().GetResult();
            DbSeeder.EnsureDemoVariantAsync(db).GetAwaiter().GetResult();
        }

        // Сервисы создают отдельный DbContext на каждую операцию.
        ITaskRepository repository = new SqliteTaskRepository(options);
        IUserService userService = new UserService(contextFactory);
        IAttemptService attemptService = new AttemptService(contextFactory);
        IVariantService variantService = new VariantService(contextFactory);
        IExportService exportService = new ExportService(contextFactory);
        ITaskAdminService taskAdminService = new TaskAdminService(contextFactory);

        Application.Run(new MainForm(
            repository,
            userService,
            attemptService,
            variantService,
            exportService,
            taskAdminService));
    }
}