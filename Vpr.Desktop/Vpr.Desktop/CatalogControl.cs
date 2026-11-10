using Vpr.Core.Contracts;

namespace Vpr.Desktop;

public class CatalogControl : UserControl
{
    private ListBox _list;
    private ITaskRepository _repo;

    public CatalogControl(ITaskRepository repo)
    {
        _repo = repo;
        
        _list = new ListBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12) };
        var title = new Label { Text = "Каталог заданий", Dock = DockStyle.Top, Height = 50, Font = new Font("Segoe UI", 20, FontStyle.Bold) };

        Controls.Add(_list);
        Controls.Add(title);

        // Запускаем загрузку не в конструкторе, а при появлении формы на экране!
        this.Load += async (s, e) => await LoadTasksAsync();
    }

    private async Task LoadTasksAsync()
    {
        _list.Items.Clear();
        _list.Items.Add("Загрузка...");
        
        try
        {
            // Правильный асинхронный вызов без .Result
            var tasks = await _repo.GetTasksAsync(new Vpr.Core.Models.TaskFilter());
            _list.Items.Clear();
            foreach (var task in tasks)
            {
                _list.Items.Add($"[{task.Grade} класс] {task.Text}");
            }
        }
        catch (Exception ex)
        {
            _list.Items.Clear();
            _list.Items.Add("Ошибка загрузки: " + ex.Message);
        }
    }
}