using Vpr.Core.Contracts;

namespace Vpr.Desktop;

public class CatalogControl : UserControl
{
    public CatalogControl(ITaskRepository repo)
    {
        var list = new ListBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12) };
        var title = new Label { Text = "Каталог заданий", Dock = DockStyle.Top, Height = 50, Font = new Font("Segoe UI", 20, FontStyle.Bold) };

        Controls.Add(list);
        Controls.Add(title);

        // Загружаем данные из заглушки
        var tasks = repo.GetTasksAsync(new Vpr.Core.Models.TaskFilter()).Result;
        foreach (var task in tasks)
        {
            list.Items.Add($"[{task.Grade} класс] {task.Text}");
        }
    }
}