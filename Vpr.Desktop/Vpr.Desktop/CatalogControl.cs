using System.Diagnostics;
using Vpr.Core.Contracts;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public sealed class CatalogControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);
    private static readonly Color CardBackground = Color.FromArgb(235, 245, 247);

    private readonly ITaskRepository _repository;
    private readonly MainForm _host;
    private readonly ComboBox _subjectFilter;
    private readonly ComboBox _gradeFilter;
    private readonly ComboBox _modeFilter;
    private readonly Button _startTestButton;
    private readonly FlowLayoutPanel _cardsPanel;
    private readonly Label _statusLabel;

    private IReadOnlyList<TaskDto> _tasks = Array.Empty<TaskDto>();
    private IReadOnlyList<TaskDto> _displayedTasks = Array.Empty<TaskDto>();
    private IReadOnlyDictionary<Guid, string> _subjectNames = new Dictionary<Guid, string>();
    private bool _initializingFilters;
    private int _filterRequestId;

    public CatalogControl(
        MainForm host,
        ITaskRepository repository)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        BackColor = PageBackground;
        Padding = new Padding(28, 22, 28, 16);

        var headerPanel = new Panel { Dock = DockStyle.Fill, BackColor = PageBackground };

        var title = new Label
        {
            Text = "Каталог заданий",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var btnImport = new Button
        {
            Text = "Импортировать вариант",
            AutoSize = true,
            MinimumSize = new Size(210, 42),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = Color.White,
            ForeColor = Turquoise,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 8, 10, 0),
            Cursor = Cursors.Hand
        };
        btnImport.FlatAppearance.BorderColor = Turquoise;
        btnImport.Click += async (_, _) =>
        {
            using var ofd = new OpenFileDialog
            {
                Title = "Импорт варианта ВПР",
                Filter = "Файлы ВПР (*.vpr;*.json)|*.vpr;*.json|Все файлы (*.*)|*.*"
            };
            if (ofd.ShowDialog(this) != DialogResult.OK)
                return;

            MaiTheme.SetLoadingState(this, true, "Импорт варианта из файла...");
            try
            {
                await _host.VariantService.ImportFromFileAsync(ofd.FileName);
                await LoadCatalogAsync();
                MessageBox.Show(this, "Вариант успешно импортирован и добавлен в базу!", "Импорт завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                MaiTheme.SetLoadingState(this, false);
                MaiTheme.ShowErrorModal($"Не удалось импортировать вариант:\n{ex.Message}");
            }
            finally
            {
                if (!IsDisposed)
                    MaiTheme.SetLoadingState(this, false);
            }
        };


        var btnExport = new Button
        {
            Text = "Экспортировать вариант",
            AutoSize = true,
            MinimumSize = new Size(210, 42),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = Color.White,
            ForeColor = Turquoise,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 8, 0, 0),
            Cursor = Cursors.Hand
        };
        btnExport.FlatAppearance.BorderColor = Turquoise;
        btnExport.Click += async (_, _) =>
        {
            MaiTheme.SetLoadingState(this, true, "Подготовка варианта к экспорту...");
            try
            {
                var customVariants = await _repository.GetCustomVariantsAsync();
                MaiTheme.SetLoadingState(this, false);

                if (customVariants.Count == 0)
                {
                    MessageBox.Show(this, "В базе пока нет созданных вариантов для экспорта. Сначала создайте вариант в конструкторе или импортируйте готовый.", "Нет вариантов", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var variantToExport = customVariants[0];

                using var sfd = new SaveFileDialog
                {
                    Title = "Экспорт варианта ВПР",
                    Filter = "Файл ВПР (*.vpr)|*.vpr|JSON файл (*.json)|*.json",
                    FileName = $"{variantToExport.Name}.vpr"
                };
                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;

                MaiTheme.SetLoadingState(this, true, "Сохранение файла...");
                string savedPath = await _host.VariantService.ExportToFileAsync(variantToExport.Id, sfd.FileName);
                MessageBox.Show(this, $"Вариант «{variantToExport.Name}» успешно экспортирован:\n{savedPath}", "Экспорт завершён", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex);
                MaiTheme.SetLoadingState(this, false);
                MaiTheme.ShowErrorModal($"Не удалось экспортировать вариант:\n{ex.Message}");
            }
            finally
            {
                if (!IsDisposed)
                    MaiTheme.SetLoadingState(this, false);
            }
        };


        var teacherButtons = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = PageBackground };
        teacherButtons.Controls.Add(btnImport);
        teacherButtons.Controls.Add(btnExport);

        headerPanel.Controls.Add(title);
        headerPanel.Controls.Add(teacherButtons);


        _subjectFilter = CreateFilterComboBox(240);
        _gradeFilter = CreateFilterComboBox(150);
        _modeFilter = CreateFilterComboBox(150);
        _modeFilter.Items.Add(new ModeFilterOption(TestMode.Exam, "Экзамен"));
        _modeFilter.Items.Add(new ModeFilterOption(TestMode.Training, "Тренировка"));
        _modeFilter.SelectedIndex = 0;
        _subjectFilter.SelectedIndexChanged += Filter_SelectedIndexChanged;
        _gradeFilter.SelectedIndexChanged += Filter_SelectedIndexChanged;
        _startTestButton = new Button
        {
            Text = "Начать тест",
            AutoSize = true,
            MinimumSize = new Size(140, 42),
            Enabled = false,
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = Turquoise,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(12, 0, 0, 0)
        };
        _startTestButton.FlatAppearance.BorderSize = 0;
        _startTestButton.Click += StartTestButton_Click;

        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            WrapContents = true,
            BackColor = PageBackground,
            Padding = new Padding(0, 6, 0, 8)
        };
        filters.Controls.Add(CreateFilterLabel("Предмет"));
        filters.Controls.Add(_subjectFilter);
        filters.Controls.Add(CreateFilterLabel("Класс"));
        filters.Controls.Add(_gradeFilter);
        filters.Controls.Add(CreateFilterLabel("Режим"));
        filters.Controls.Add(_modeFilter);
        filters.Controls.Add(_startTestButton);

        _cardsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = PageBackground,
            Padding = new Padding(2, 10, 2, 10)
        };

        _statusLabel = new Label
        {
            Text = "Загрузка каталога...",
            AutoSize = true,
            Font = new Font("Segoe UI", 11),
            ForeColor = Color.Gray,
            Margin = new Padding(8, 12, 8, 8)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = PageBackground,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(headerPanel, 0, 0);
        layout.Controls.Add(filters, 0, 1);
        layout.Controls.Add(_cardsPanel, 0, 2);
        Controls.Add(layout);

        Load += async (_, _) => await LoadCatalogAsync();
    }

    private static ComboBox CreateFilterComboBox(int width)
    {
        return new ComboBox
        {
            Width = width,
            Height = 34,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10.5F),
            BackColor = Color.White,
            ForeColor = DarkText,
            Margin = new Padding(8, 2, 20, 2),
            AccessibleRole = AccessibleRole.ComboBox
        };
    }

    private static Label CreateFilterLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 8, 0, 0)
        };
    }

    private async Task LoadCatalogAsync()
    {
        MaiTheme.SetLoadingState(this, true, "Загрузка каталога...");
        try
        {
            var subjectsTask = _repository.GetSubjectsAsync();
            var tasksTask = _repository.GetTasksAsync(new TaskFilter());
            await Task.WhenAll(subjectsTask, tasksTask);

            if (IsDisposed) return;

            var subjects = await subjectsTask;
            _tasks = await tasksTask;
            _subjectNames = subjects.ToDictionary(subject => subject.Id, subject => subject.Name);

            PopulateFilters(subjects);
            RenderCards(_tasks);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
            {
                MaiTheme.SetLoadingState(this, false);
                if (MaiTheme.ShowErrorModal("Не удалось загрузить каталог. Проверьте локальную базу данных."))
                    await LoadCatalogAsync();
            }
        }
        finally
        {
            if (!IsDisposed) MaiTheme.SetLoadingState(this, false);
        }
    }


    private void PopulateFilters(IReadOnlyList<SubjectDto> subjects)
    {
        _initializingFilters = true;
        try
        {
            _subjectFilter.Items.Clear();
            _subjectFilter.Items.Add(new SubjectFilterOption(null, "Все предметы"));
            foreach (var subject in subjects)
                _subjectFilter.Items.Add(new SubjectFilterOption(subject.Id, subject.Name));
            _subjectFilter.SelectedIndex = 0;

            _gradeFilter.Items.Clear();
            _gradeFilter.Items.Add(new GradeFilterOption(null, "Все классы"));
            foreach (var grade in _tasks.Select(task => task.Grade).Distinct().OrderBy(grade => grade))
                _gradeFilter.Items.Add(new GradeFilterOption(grade, $"{grade} класс"));
            _gradeFilter.SelectedIndex = 0;
        }
        finally
        {
            _initializingFilters = false;
        }
    }

    private async void Filter_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_initializingFilters)
            return;

        var subjectId = (_subjectFilter.SelectedItem as SubjectFilterOption)?.Id;
        var grade = (_gradeFilter.SelectedItem as GradeFilterOption)?.Grade;
        await LoadFilteredTasksAsync(subjectId, grade);
    }

    private async Task LoadFilteredTasksAsync(Guid? subjectId, int? grade)
    {
        var requestId = ++_filterRequestId;
        MaiTheme.SetLoadingState(this, true, "Применение фильтров...");
        try
        {
            var filter = new TaskFilter(SubjectId: subjectId, Grade: grade);
            var tasks = await _repository.GetTasksAsync(filter);

            if (IsDisposed || requestId != _filterRequestId) return;

            RenderCards(tasks);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed && requestId == _filterRequestId)
            {
                MaiTheme.SetLoadingState(this, false);
                if (MaiTheme.ShowErrorModal("Не удалось применить фильтр. Проверьте локальную базу данных."))
                    await LoadFilteredTasksAsync(subjectId, grade);
            }
        }
        finally
        {
            if (!IsDisposed && requestId == _filterRequestId)
                MaiTheme.SetLoadingState(this, false);
        }
    }


    private void RenderCards(IEnumerable<TaskDto> tasks)
    {
        _cardsPanel.SuspendLayout();
        _cardsPanel.Controls.Clear();

        var taskList = tasks
     .GroupBy(t => new { t.SubjectId, Text = t.Text.Trim() })
     .Select(g => g.First())
     .ToList();

        _displayedTasks = taskList;
        _startTestButton.Enabled = taskList.Count > 0 && _host.AuthenticatedUserId.HasValue;
        if (taskList.Count == 0)
        {
            SetStatus(_tasks.Count == 0
                ? "В базе пока нет заданий."
                : "По выбранным фильтрам заданий не найдено.");
            _cardsPanel.ResumeLayout();
            return;
        }

        _statusLabel.Text = string.Empty;
        foreach (var task in taskList)
            _cardsPanel.Controls.Add(CreateTaskCard(task));

        _cardsPanel.ResumeLayout();
    }

    private async void StartTestButton_Click(object? sender, EventArgs e)
    {
        var selectedTasks = _displayedTasks;
        if (_host.AuthenticatedUserId is null || selectedTasks.Count == 0)
            return;

        _startTestButton.Enabled = false;
        try
        {
            await _host.OpenTestAsync(selectedTasks, SelectedMode);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (MaiTheme.ShowErrorModal("Не удалось подготовить вариант теста. Проверьте локальную базу данных."))
                StartTestButton_Click(sender, e);

        }
        finally
        {
            if (!IsDisposed)
            {
                _startTestButton.Enabled =
                    _displayedTasks.Count > 0 && _host.AuthenticatedUserId.HasValue;
            }
        }
    }

    private Control CreateTaskCard(TaskDto task)
    {
        var card = new Panel
        {
            Size = new Size(380, 250), // Увеличили с 320x224
            BackColor = CardBackground,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 24, 24),
            Padding = new Padding(18)
        };
        var subjectName = _subjectNames.TryGetValue(task.SubjectId, out var name)
    ? name
    : "Предмет";


        var subjectLabel = new Label
        {
            Text = subjectName,
            Location = new Point(18, 16),
            Size = new Size(340, 26),
            Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold),
            ForeColor = Turquoise,
            AutoEllipsis = true
        };

        var questionLabel = new Label
        {
            Text = task.Text,
            Location = new Point(18, 48),
            Size = new Size(340, 88), // Больше места под текст самого задания
            AutoSize = false,
            Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
            ForeColor = DarkText,
            AutoEllipsis = true
        };

        var detailsLabel = new Label
        {
            Text = $"{task.Grade} класс  •  {task.Type}",
            Location = new Point(18, 144),
            Size = new Size(340, 24),
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = Color.FromArgb(112, 128, 144),
            AutoEllipsis = true
        };

        var detailsButton = new Button
        {
            Text = "Пройти задание",
            Location = new Point(18, 180),
            Size = new Size(340, 44), // Крупная кнопка на всю ширину карточки
            Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
            BackColor = Turquoise,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            AccessibleName = $"Пройти задание: {task.Text}"
        };

        detailsButton.FlatAppearance.BorderSize = 0;
        detailsButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 168, 196);

        EventHandler openTask = async (_, _) => await OpenTaskAsync(task, SelectedMode);
        card.Cursor = Cursors.Hand;
        subjectLabel.Cursor = Cursors.Hand;
        questionLabel.Cursor = Cursors.Hand;
        detailsLabel.Cursor = Cursors.Hand;
        card.Click += openTask;
        subjectLabel.Click += openTask;
        questionLabel.Click += openTask;
        detailsLabel.Click += openTask;
        detailsButton.Click += openTask;

        card.Controls.Add(subjectLabel);
        card.Controls.Add(questionLabel);
        card.Controls.Add(detailsLabel);
        card.Controls.Add(detailsButton);
        return card;
    }

    private async Task OpenTaskAsync(TaskDto task, TestMode mode)
    {
        if (_host.AuthenticatedUserId is null)
            return;

        try
        {
            await _host.OpenTestAsync(new[] { task }, mode);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (MaiTheme.ShowErrorModal("Не удалось открыть задание. Проверьте локальную базу данных."))
                await OpenTaskAsync(task, mode);

        }
    }

    private TestMode SelectedMode =>
        (_modeFilter.SelectedItem as ModeFilterOption)?.Mode ?? TestMode.Exam;

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
        _cardsPanel.SuspendLayout();
        _cardsPanel.Controls.Clear();
        _cardsPanel.Controls.Add(_statusLabel);
        _cardsPanel.ResumeLayout();
    }

    private sealed record SubjectFilterOption(Guid? Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record GradeFilterOption(int? Grade, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record ModeFilterOption(TestMode Mode, string Name)
    {
        public override string ToString() => Name;
    }
}
