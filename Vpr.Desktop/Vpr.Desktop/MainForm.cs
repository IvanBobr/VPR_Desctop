using Vpr.Core.Contracts;

namespace Vpr.Desktop;

public partial class MainForm : Form
{
    private Panel _contentPanel;
    
    // Свойство для передачи репозитория в другие экраны (Login, Catalog, Test)
    public ITaskRepository Repository { get; }

    public MainForm(ITaskRepository repository)
    {
        // Инициализируем свойство
        Repository = repository; 
        
        Text = "ВПР.СП";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // 1. Создаем боковое меню (ОДИН РАЗ)
        var menu = new Panel { Dock = DockStyle.Left, Width = 200, BackColor = Color.FromArgb(33, 37, 41) };

        // Кнопка Каталога
        var btnCatalog = new Button { Text = "Каталог", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(Repository)); // Используем свойство Repository
        menu.Controls.Add(btnCatalog);

        // Кнопка Теста
        var btnTest = new Button { Text = "Пройти тест", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        btnTest.Click += (s, e) => ShowScreen(new TestControl(this));
        menu.Controls.Add(btnTest);

        // 2. Создаем рабочую область (ОДИН РАЗ)
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        // 3. Добавляем на форму
        Controls.Add(_contentPanel);
        Controls.Add(menu);

        // 4. При запуске показываем экран Входа (как сделал Копилот)
        ShowScreen(new LoginControl(this));
    }

    public void ShowScreen(UserControl screen)
    {
        _contentPanel.Controls.Clear();
        screen.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(screen);
    }
}