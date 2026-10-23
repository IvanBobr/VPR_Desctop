using Vpr.Core.Mocks;
using Vpr.Core.Contracts;

namespace Vpr.Desktop;

public partial class MainForm : Form
{
    private Panel _contentPanel;
    private MockTaskRepository _tasks = new();

    public MainForm()
    {
        Text = "ВПР.СП";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // Панель меню (слева)
        var menu = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Color.FromArgb(33, 37, 41) };

        var btnCatalog = new Button { Text = "Каталог", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(_tasks));

        menu.Controls.Add(btnCatalog);

        // Рабочая область (справа)
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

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