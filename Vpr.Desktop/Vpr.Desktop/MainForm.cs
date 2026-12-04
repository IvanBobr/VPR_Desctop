using Vpr.Core.Contracts;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public partial class MainForm : Form
{
    private const string RoleStudent = "Student";
    private const string RoleTeacher = "Teacher";
    private const string RoleAdmin = "Admin";

    // Один тест — случайная выборка заданий, а не все 135 из базы.
    private const int TasksPerTest = 10;

    private Panel _contentPanel;
    private Panel _menu;

    // Свойство для передачи репозитория в другие экраны (Login, Catalog, Test)
    public ITaskRepository Repository { get; }
    public IUserService UserService { get; }
    public IAttemptService AttemptService { get; }
    public IVariantService VariantService { get; }
    public IExportService ExportService { get; }
    public ITaskAdminService TaskAdminService { get; }
    public Guid? AuthenticatedUserId { get; private set; }
    public string? UserRole { get; private set; }

    public MainForm(
        ITaskRepository repository,
        IUserService userService,
        IAttemptService attemptService,
        IVariantService variantService,
        IExportService exportService,
        ITaskAdminService taskAdminService)
    {
        Repository = repository ?? throw new ArgumentNullException(nameof(repository));
        UserService = userService ?? throw new ArgumentNullException(nameof(userService));
        AttemptService = attemptService ?? throw new ArgumentNullException(nameof(attemptService));
        VariantService = variantService ?? throw new ArgumentNullException(nameof(variantService));
        ExportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
        TaskAdminService = taskAdminService ?? throw new ArgumentNullException(nameof(taskAdminService));

        Text = "ВПР.СП";
        Size = new Size(1280, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // 1. Создаем боковое меню (ОДИН РАЗ). Кнопки добавляются при входе, по роли.
        _menu = new Panel
        {
            Dock = DockStyle.Left,
            Width = 200,
            BackColor = Color.FromArgb(33, 37, 41),
            Visible = false
        };

        // 2. Создаем рабочую область (ОДИН РАЗ)
        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        // 3. Добавляем на форму
        Controls.Add(_contentPanel);
        Controls.Add(_menu);

        // 4. При запуске показываем экран Входа
        ShowScreen(new LoginControl(this, UserService));
    }

    public void SetAuthenticatedUser(Guid userId, string? role)
    {
        AuthenticatedUserId = userId;
        UserRole = role;
        BuildMenu();
    }

    public void ShowScreen(UserControl screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        _menu.Visible = AuthenticatedUserId.HasValue && screen is not LoginControl;
        _contentPanel.Controls.Clear();
        screen.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(screen);
    }

    private bool IsRole(string role) =>
        string.Equals(UserRole, role, StringComparison.OrdinalIgnoreCase);

    // Ученик: Каталог, Пройти тест, Кабинет. Учитель: Каталог, Конструктор. Админ: Каталог, Админка.
    private void BuildMenu()
    {
        foreach (var old in _menu.Controls.Cast<Control>().ToList())
        {
            _menu.Controls.Remove(old);
            old.Dispose();
        }

        if (AuthenticatedUserId is not Guid userId)
            return;

        var items = new List<Button>();

        var btnCatalog = CreateMenuButton("Каталог");
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(this, Repository));
        items.Add(btnCatalog);

        if (IsRole(RoleStudent))
        {
            var btnStartTest = CreateMenuButton("Пройти тест");
            btnStartTest.Click += async (s, e) => await StartDefaultTestAsync(btnStartTest);
            items.Add(btnStartTest);

            var btnCabinet = CreateMenuButton("Кабинет");
            btnCabinet.Click += (s, e) => ShowScreen(new CabinetControl(this, userId, ExportService));
            items.Add(btnCabinet);
        }
        else if (IsRole(RoleTeacher))
        {
            var btnBuilder = CreateMenuButton("Конструктор");
            btnBuilder.Click += (s, e) => ShowScreen(new VariantBuilderControl(this, Repository));
            items.Add(btnBuilder);
        }
        else if (IsRole(RoleAdmin))
        {
            var btnAdmin = CreateMenuButton("Админка");
            btnAdmin.Click += (s, e) => ShowScreen(new AdminControl(Repository, TaskAdminService, userId));
            items.Add(btnAdmin);
        }

        // Dock = Top: кнопка, добавленная последней, оказывается сверху,
        // поэтому добавляем в обратном порядке, чтобы «Каталог» был первым.
        for (var i = items.Count - 1; i >= 0; i--)
            _menu.Controls.Add(items[i]);
    }

    public async Task OpenTestAsync(IReadOnlyList<TaskDto> tasks, TestMode mode)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        if (AuthenticatedUserId is not Guid userId)
            throw new InvalidOperationException("Для прохождения теста необходимо войти в систему.");
        if (tasks.Count == 0)
            throw new ArgumentException("Для теста требуется хотя бы одно задание.", nameof(tasks));

        var subjectId = tasks[0].SubjectId;
        var variantId = await Repository.GetOrCreateDemoVariantAsync(subjectId);
        // В один тест берём случайное подмножество заданий (10 из всех по предмету).
        var testTasks = tasks
            .Where(task => task.SubjectId == subjectId)
            .OrderBy(_ => Guid.NewGuid())
            .Take(TasksPerTest)
            .ToList();

        ShowScreen(new TestControl(this, userId, variantId, MaskAnswers(testTasks), AttemptService, mode));
    }

    // Запускает тест по конкретному варианту (например, созданному учителем)
    // с лимитом времени, который задал учитель.
    public async Task OpenVariantAsync(Guid variantId, int timeLimitMinutes)
    {
        if (AuthenticatedUserId is not Guid userId)
            throw new InvalidOperationException("Для прохождения теста необходимо войти в систему.");

        var tasks = (await Repository.GetVariantTasksAsync(variantId)).ToList();
        if (tasks.Count == 0)
            throw new InvalidOperationException("В выбранном варианте нет заданий.");

        ShowScreen(new TestControl(
            this, userId, variantId, MaskAnswers(tasks), AttemptService, TestMode.Exam, timeLimitMinutes));
    }

    private async Task StartDefaultTestAsync(Button button)
    {
        if (AuthenticatedUserId is null)
            return;

        button.Enabled = false;
        try
        {
            var tasks = await Repository.GetTasksAsync(new TaskFilter());
            if (tasks.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "В базе пока нет заданий для теста.",
                    "Нет заданий",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            await OpenTestAsync(tasks, TestMode.Exam);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось подготовить тест. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                button.Enabled = AuthenticatedUserId.HasValue;
        }
    }

    // ТЗ FR-07: учитель и администратор видят правильные ответы, ученик — нет.
    private bool CanSeeAnswers => IsRole(RoleTeacher) || IsRole(RoleAdmin);

    private List<TaskDto> MaskAnswers(IReadOnlyList<TaskDto> tasks) =>
        CanSeeAnswers
            ? tasks.ToList()
            : tasks.Select(task => task with { Answer = null, Solution = null }).ToList();

    private static Button CreateMenuButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Dock = DockStyle.Top,
            Height = 50,
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            BackColor = Color.FromArgb(33, 37, 41),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 58, 64);
        return button;
    }
}