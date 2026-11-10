using Microsoft.EntityFrameworkCore;
using Vpr.Core.Contracts;
using Vpr.Data;
using Vpr.Data.Repositories;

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

        // Автоматически применяем миграции при запуске
        using (var db = new AppDbContext(options))
        {
            db.Database.Migrate();
            DbInitializer.SeedAsync(db).GetAwaiter().GetResult();
        }

        // Передаем реальный репозиторий в UI
        ITaskRepository repository = new SqliteTaskRepository(options);
        Application.Run(new MainForm(repository));
    }
}