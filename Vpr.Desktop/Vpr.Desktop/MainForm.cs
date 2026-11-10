using Vpr.Core.Contracts;

namespace Vpr.Desktop;

public partial class MainForm : Form
{
    private Panel _contentPanel;
    private ITaskRepository _repository;

    public MainForm(ITaskRepository repository)
    {
        _repository = repository; 
        Text = "ВПР.СП";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // 1. Создаем боковое меню (ОДИН РАЗ)
        var menu = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Color.FromArgb(33, 37, 41) };

        var btnCatalog = new Button { Text = "Каталог", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        // Передаем правильную переменную _repository
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(_repository)); 

        menu.Controls.Add(btnCatalog);

        // 2. Создаем рабочую область (ОДИН РАЗ)
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        // 3. Добавляем на форму
        Controls.Add(_contentPanel);
        Controls.Add(menu);
    }

    public void ShowScreen(UserControl screen)
    {
        _contentPanel.Controls.Clear();
        screen.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(screen);
    }
}