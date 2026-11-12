using Vpr.Core.Contracts;
using Vpr.Core.Interfaces;

namespace Vpr.Desktop;

public partial class MainForm : Form
{
    private Panel _contentPanel;
    private Panel _menu;

    // Свойство для передачи репозитория в другие экраны (Login, Catalog, Test)
    public ITaskRepository Repository { get; }
    public IUserService UserService { get; }
    public IAttemptService AttemptService { get; }
    public Guid? AuthenticatedUserId { get; private set; }

    public MainForm(
        ITaskRepository repository,
        IUserService userService,
        IAttemptService attemptService)
    {
        Repository = repository ?? throw new ArgumentNullException(nameof(repository));
        UserService = userService ?? throw new ArgumentNullException(nameof(userService));
        AttemptService = attemptService ?? throw new ArgumentNullException(nameof(attemptService));
        
        Text = "ВПР.СП";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // 1. Создаем боковое меню (ОДИН РАЗ)
        _menu = new Panel
        {
            Dock = DockStyle.Left,
            Width = 200,
            BackColor = Color.FromArgb(33, 37, 41),
            Visible = false
        };

        // Кнопка Каталога
        var btnCatalog = new Button { Text = "Каталог", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(Repository)); // Используем свойство Repository
        _menu.Controls.Add(btnCatalog);

        // Кнопка Теста
        var btnTest = new Button { Text = "Пройти тест", Dock = DockStyle.Top, Height = 50, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        btnTest.Click += (s, e) => ShowScreen(new TestControl(this, AttemptService));
        _menu.Controls.Add(btnTest);

        // 2. Создаем рабочую область (ОДИН РАЗ)
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        // 3. Добавляем на форму
        Controls.Add(_contentPanel);
        Controls.Add(_menu);

        // 4. При запуске показываем экран Входа (как сделал Копилот)
        ShowScreen(new LoginControl(this, UserService));
    }

    public void SetAuthenticatedUser(Guid userId)
    {
        AuthenticatedUserId = userId;
    }

    public void ShowScreen(UserControl screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        _menu.Visible = AuthenticatedUserId.HasValue && screen is not LoginControl;
        _contentPanel.Controls.Clear();
        screen.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(screen);
    }
}