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

        var title = new Label
        {
            Text = "Каталог заданий",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var header = new Panel { Dock = DockStyle.Fill, BackColor = PageBackground };
        header.Controls.Add(title);

        // Экспорт/импорт вариантов доступны только учителю.
        if (string.Equals(_host.UserRole, "Teacher", StringComparison.OrdinalIgnoreCase))
        {
            var importButton = new Button
            {
                Text = "Импортировать вариант",
                AutoSize = true,
                MinimumSize = new Size(200, 40),
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = Turquoise,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 8, 10, 0),
                Cursor = Cursors.Hand,
                AccessibleName = "Импортировать вариант из файла .vpr"
            };
            importButton.FlatAppearance.BorderColor = Turquoise;
            importButton.Click += async (_, _) => await ImportVariantAsync();

            var exportButton = new Button
            {
                Text = "Экспортировать вариант",
                AutoSize = true,
                MinimumSize = new Size(200, 40),
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                BackColor = Turquoise,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 8, 0, 0),
                Cursor = Cursors.Hand,
                AccessibleName = "Экспортировать выбранный вариант в файл .vpr"
            };
            exportButton.FlatAppearance.BorderSize = 0;
            exportButton.Click += async (_, _) => await ExportVariantAsync();

            var teacherButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                WrapContents = false,
                BackColor = PageBackground
            };
            teacherButtons.Controls.Add(importButton);
            teacherButtons.Controls.Add(exportButton);
            header.Controls.Add(teacherButtons);
        }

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
            WrapContents = false,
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
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(filters, 0, 1);
        layout.Controls.Add(_cardsPanel, 0, 2);
        Controls.Add(layout);

        Load += async (_, _) => await LoadCatalogAsync();

        MaiTheme.ApplyMaiStyle(this);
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
        SetStatus("Загрузка каталога...");

        try
        {
            var subjectsTask = _repository.GetSubjectsAsync();
            var tasksTask = _repository.GetTasksAsync(new TaskFilter());
            await Task.WhenAll(subjectsTask, tasksTask);

            if (IsDisposed)
                return;

            var subjects = await subjectsTask;
            _tasks = MaskAnswers(await tasksTask);
            _subjectNames = subjects.ToDictionary(subject => subject.Id, subject => subject.Name);

            PopulateFilters(subjects);
            RenderCards(_tasks);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            SetStatus("Не удалось загрузить каталог. Проверьте локальную базу данных.");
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
        SetStatus("Загрузка заданий...");

        try
        {
            var filter = new TaskFilter(SubjectId: subjectId, Grade: grade);
            var tasks = await _repository.GetTasksAsync(filter);

            if (IsDisposed || requestId != _filterRequestId)
                return;

            RenderCards(MaskAnswers(tasks));
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed && requestId == _filterRequestId)
                SetStatus("Не удалось применить фильтр. Проверьте локальную базу данных.");
        }
    }

    // ТЗ FR-07: ученик не должен получать правильные ответы и решения.
    private IReadOnlyList<TaskDto> MaskAnswers(IReadOnlyList<TaskDto> tasks)
    {
        if (string.Equals(_host.UserRole, "Teacher", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(_host.UserRole, "Admin", StringComparison.OrdinalIgnoreCase))
        {
            return tasks;
        }

        return tasks.Select(task => task with { Answer = null, Solution = null }).ToList();
    }

    private void RenderCards(IEnumerable<TaskDto> tasks)
    {
        _cardsPanel.SuspendLayout();
        ClearCardControls();

        var taskList = tasks.ToList();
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
            MessageBox.Show(
                this,
                "Не удалось подготовить вариант теста. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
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

    // Экспорт выбранного учителем варианта в файл .vpr (картинки упаковываются в архив).
    private async Task ExportVariantAsync()
    {
        IReadOnlyList<VariantDto> variants;
        MaiTheme.SetLoadingState(this, true, "Загрузка списка вариантов...");
        try
        {
            variants = await _repository.GetAllVariantsAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MaiTheme.SetLoadingState(this, false);
            MaiTheme.ShowErrorModal("Не удалось загрузить список вариантов. Проверьте локальную базу данных.");
            return;
        }
        finally
        {
            if (!IsDisposed)
                MaiTheme.SetLoadingState(this, false);
        }

        if (variants.Count == 0)
        {
            MessageBox.Show(
                this,
                "В базе пока нет вариантов для экспорта. Сначала создайте вариант в конструкторе.",
                "Нет вариантов",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var selected = PromptForVariant(variants);
        if (selected is null)
            return;

        using var dialog = new SaveFileDialog
        {
            Title = "Экспорт варианта ВПР",
            Filter = "Файл ВПР (*.vpr)|*.vpr",
            FileName = MakeSafeFileName(selected.Name) + ".vpr",
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        MaiTheme.SetLoadingState(this, true, "Сохранение варианта...");
        try
        {
            var savedPath = await _host.VariantService.ExportToFileAsync(selected.Id, dialog.FileName);
            MaiTheme.SetLoadingState(this, false);
            MessageBox.Show(
                this,
                $"Вариант «{selected.Name}» экспортирован.{Environment.NewLine}{savedPath}",
                "Экспорт завершён",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MaiTheme.SetLoadingState(this, false);
            MaiTheme.ShowErrorModal($"Не удалось экспортировать вариант: {ex.Message}");
        }
        finally
        {
            if (!IsDisposed)
                MaiTheme.SetLoadingState(this, false);
        }
    }

    // Импорт варианта из .vpr: вариант, задания и картинки добавляются в локальную базу.
    private async Task ImportVariantAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Импорт варианта ВПР",
            Filter = "Файлы ВПР (*.vpr)|*.vpr|Все файлы (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        MaiTheme.SetLoadingState(this, true, "Импорт варианта...");
        try
        {
            await _host.VariantService.ImportFromFileAsync(dialog.FileName);
            MaiTheme.SetLoadingState(this, false);
            await LoadCatalogAsync();
            MessageBox.Show(
                this,
                "Вариант импортирован и добавлен в базу.",
                "Импорт завершён",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MaiTheme.SetLoadingState(this, false);
            MaiTheme.ShowErrorModal($"Не удалось импортировать вариант: {ex.Message}");
        }
        finally
        {
            if (!IsDisposed)
                MaiTheme.SetLoadingState(this, false);
        }
    }

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var symbol in value)
            builder.Append(invalid.Contains(symbol) ? '_' : symbol);

        var result = builder.ToString().Trim();
        return result.Length == 0 ? "variant" : result;
    }

    // Модальное окно выбора варианта: экспортируется выбранный, а не первый из списка.
    private VariantDto? PromptForVariant(IReadOnlyList<VariantDto> variants)
    {
        using var dialog = new Form
        {
            Text = "Выбор варианта для экспорта",
            Size = new Size(600, 460),
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            BackColor = Color.White,
            Padding = new Padding(16),
            ShowInTaskbar = false
        };

        var list = new ListBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 11),
            IntegralHeight = false,
            AccessibleName = "Список вариантов для экспорта"
        };
        foreach (var variant in variants)
            list.Items.Add(new VariantOption(variant));
        if (list.Items.Count > 0)
            list.SelectedIndex = 0;

        var okButton = new Button
        {
            Text = "Экспортировать",
            DialogResult = DialogResult.OK,
            AutoSize = true,
            MinimumSize = new Size(150, 40),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = Turquoise,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(8, 0, 0, 0)
        };
        okButton.FlatAppearance.BorderSize = 0;

        var cancelButton = new Button
        {
            Text = "Отмена",
            DialogResult = DialogResult.Cancel,
            AutoSize = true,
            MinimumSize = new Size(110, 40),
            Font = new Font("Segoe UI", 10),
            ForeColor = DarkText,
            FlatStyle = FlatStyle.Flat
        };
        cancelButton.FlatAppearance.BorderColor = Turquoise;

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Height = 56,
            BackColor = Color.White,
            Padding = new Padding(0, 8, 0, 0)
        };
        buttons.Controls.Add(okButton);
        buttons.Controls.Add(cancelButton);

        dialog.Controls.Add(list);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = okButton;
        dialog.CancelButton = cancelButton;

        return dialog.ShowDialog(this) == DialogResult.OK && list.SelectedItem is VariantOption option
            ? option.Variant
            : null;
    }

    private Control CreateTaskCard(TaskDto task)
    {
        var card = new Panel
        {
            Size = new Size(320, 220),
            BackColor = CardBackground,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 24, 24),
            Padding = new Padding(14)
        };

        var subjectName = _subjectNames.TryGetValue(task.SubjectId, out var name)
            ? name
            : "Предмет";

        var subjectLabel = new Label
        {
            Text = subjectName,
            Location = new Point(14, 12),
            Size = new Size(278, 24),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            ForeColor = Turquoise,
            AutoEllipsis = true
        };

        var questionLabel = new Label
        {
            Text = task.Text,
            Location = new Point(14, 42),
            Size = new Size(278, 74),
            AutoSize = false,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = DarkText,
            AutoEllipsis = true
        };

        var taskImage = TaskImageLoader.TryLoad(task.ImageName);
        PictureBox? imagePreview = null;
        if (taskImage is not null)
        {
            questionLabel.Size = new Size(174, 74);
            imagePreview = new PictureBox
            {
                Image = taskImage,
                Location = new Point(202, 42),
                Size = new Size(90, 74),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Cursor = Cursors.Hand,
                AccessibleName = $"Иллюстрация: {task.Text}"
            };
        }

        var detailsLabel = new Label
        {
            Text = $"{task.Grade} класс  •  {task.Type}",
            Location = new Point(14, 118),
            Size = new Size(278, 22),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(112, 128, 144),
            AutoEllipsis = true
        };

        var detailsButton = new Button
        {
            Text = "Пройти задание",
            Location = new Point(14, 150),
            Size = new Size(278, 38),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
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
        if (imagePreview is not null)
            imagePreview.Click += openTask;

        card.Controls.Add(subjectLabel);
        card.Controls.Add(questionLabel);
        if (imagePreview is not null)
        {
            card.Controls.Add(imagePreview);
            card.Disposed += (_, _) => taskImage?.Dispose();
        }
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
            MessageBox.Show(
                this,
                "Не удалось открыть задание. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private TestMode SelectedMode =>
        (_modeFilter.SelectedItem as ModeFilterOption)?.Mode ?? TestMode.Exam;

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
        _cardsPanel.SuspendLayout();
        ClearCardControls();
        _cardsPanel.Controls.Add(_statusLabel);
        _cardsPanel.ResumeLayout();
    }

    private void ClearCardControls()
    {
        foreach (var control in _cardsPanel.Controls.Cast<Control>().ToArray())
        {
            if (!ReferenceEquals(control, _statusLabel))
                control.Dispose();
        }

        _cardsPanel.Controls.Clear();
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

    private sealed record VariantOption(VariantDto Variant)
    {
        public override string ToString() =>
            $"{Variant.Name} — {Variant.SubjectName}, заданий: {Variant.TaskCount}, {Variant.TimeLimit} мин";
    }
}
