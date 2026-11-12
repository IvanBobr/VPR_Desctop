using Vpr.Core.Contracts;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;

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

        var btnCatalog = CreateMenuButton("Каталог");
        btnCatalog.Click += (s, e) => ShowScreen(new CatalogControl(this, Repository));
        var btnStartTest = CreateMenuButton("Пройти тест");
        btnStartTest.Click += async (s, e) => await StartDefaultTestAsync(btnStartTest);
        _menu.Controls.Add(btnStartTest);
        _menu.Controls.Add(btnCatalog);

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

    public async Task OpenTestAsync(IReadOnlyList<TaskDto> tasks, TestMode mode)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        if (AuthenticatedUserId is not Guid userId)
            throw new InvalidOperationException("Для прохождения теста необходимо войти в систему.");
        if (tasks.Count == 0)
            throw new ArgumentException("Для теста требуется хотя бы одно задание.", nameof(tasks));

        var subjectId = tasks[0].SubjectId;
        var variantId = await Repository.GetOrCreateDemoVariantAsync(subjectId);
        var testTasks = tasks
            .Where(task => task.SubjectId == subjectId)
            .ToList();

        ShowScreen(new TestControl(this, userId, variantId, testTasks, AttemptService, mode));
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