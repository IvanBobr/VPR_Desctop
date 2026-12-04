using System.Diagnostics;
using Vpr.Core.Contracts;
using Vpr.Core.Interfaces;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public sealed class AdminControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);

    private readonly ITaskRepository _repository;
    private readonly ITaskAdminService _adminService;
    private readonly Guid? _ownerUserId;
    private readonly DataGridView _grid;
    private readonly Label _statusLabel;
    private readonly List<SubjectDto> _subjects = new();
    private readonly Dictionary<Guid, TaskDto> _tasksById = new();

    public AdminControl(ITaskRepository repository, ITaskAdminService adminService, Guid? ownerUserId = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _adminService = adminService ?? throw new ArgumentNullException(nameof(adminService));
        _ownerUserId = ownerUserId;
        BackColor = PageBackground;
        Padding = new Padding(28, 22, 28, 16);

        var title = new Label
        {
            Text = "Администрирование заданий",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var btnAdd = CreateActionButton("Добавить задание", Turquoise);
        var btnEdit = CreateActionButton("Изменить", Turquoise);
        var btnDelete = CreateActionButton("Удалить", DarkText);
        btnAdd.Click += async (_, _) => await AddTaskAsync();
        btnEdit.Click += async (_, _) => await EditTaskAsync();
        btnDelete.Click += async (_, _) => await DeleteTaskAsync();

        _statusLabel = new Label
        {
            Text = "Загрузка заданий...",
            AutoSize = true,
            Font = new Font("Segoe UI", 11),
            ForeColor = Color.Gray,
            Margin = new Padding(8, 10, 0, 0)
        };

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            WrapContents = false,
            BackColor = PageBackground,
            Padding = new Padding(0, 6, 0, 8)
        };
        buttons.Controls.Add(btnAdd);
        buttons.Controls.Add(btnEdit);
        buttons.Controls.Add(btnDelete);
        buttons.Controls.Add(_statusLabel);

        _grid = CreateGrid();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Предмет", FillWeight = 16 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Класс", FillWeight = 8 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Тип", FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Задание", FillWeight = 52 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ответ", FillWeight = 14 });

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = PageBackground,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        layout.Controls.Add(_grid, 0, 2);
        Controls.Add(layout);

        Load += async (_, _) => await LoadTasksAsync();

        MaiTheme.ApplyMaiStyle(this);
    }

    private async Task LoadTasksAsync()
    {
        try
        {
            var subjectsTask = _repository.GetSubjectsAsync();
            var tasksTask = _repository.GetTasksAsync(new TaskFilter());
            await Task.WhenAll(subjectsTask, tasksTask);

            if (IsDisposed)
                return;

            var subjects = await subjectsTask;
            var subjectNames = subjects.ToDictionary(subject => subject.Id, subject => subject.Name);
            var tasks = await tasksTask;

            _subjects.Clear();
            _subjects.AddRange(subjects);

            _tasksById.Clear();
            _grid.Rows.Clear();
            foreach (var task in tasks)
            {
                var subjectName = subjectNames.TryGetValue(task.SubjectId, out var name) ? name : "—";
                var index = _grid.Rows.Add(subjectName, task.Grade, task.Type, task.Text, task.Answer ?? string.Empty);
                _grid.Rows[index].Tag = task.Id;
                _tasksById[task.Id] = task;
            }

            _statusLabel.ForeColor = DarkText;
            _statusLabel.Text = $"Заданий: {tasks.Count}";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
                _statusLabel.Text = "Не удалось загрузить задания. Проверьте локальную базу данных.";
        }
    }

    private async Task AddTaskAsync()
    {
        if (_subjects.Count == 0)
        {
            MessageBox.Show(
                this,
                "В базе нет предметов. Сначала заполните базу демонстрационными данными.",
                "Добавление задания",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        using var editor = new TaskEditorForm(_subjects, null);
        if (editor.ShowDialog(this) != DialogResult.OK)
            return;

        await RunAdminActionAsync("Не удалось добавить задание.", async () =>
        {
            await _adminService.CreateTaskAsync(editor.Task, _ownerUserId);
            await LoadTasksAsync();
        });
    }

    private async Task EditTaskAsync()
    {
        var task = GetSelectedTask();
        if (task is null)
            return;

        using var editor = new TaskEditorForm(_subjects, task);
        if (editor.ShowDialog(this) != DialogResult.OK)
            return;

        await RunAdminActionAsync("Не удалось изменить задание.", async () =>
        {
            await _adminService.UpdateTaskAsync(editor.Task, _ownerUserId);
            await LoadTasksAsync();
        });
    }

    private async Task DeleteTaskAsync()
    {
        var task = GetSelectedTask();
        if (task is null)
            return;

        var confirm = MessageBox.Show(
            this,
            $"Удалить задание «{Shorten(task.Text)}»?",
            "Удаление задания",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
            return;

        await RunAdminActionAsync("Не удалось удалить задание.", async () =>
        {
            await _adminService.DeleteTaskAsync(task.Id, _ownerUserId);
            await LoadTasksAsync();
        });
    }

    private TaskDto? GetSelectedTask()
    {
        if (_grid.SelectedRows.Count > 0 &&
            _grid.SelectedRows[0].Tag is Guid taskId &&
            _tasksById.TryGetValue(taskId, out var task))
        {
            return task;
        }

        MessageBox.Show(
            this,
            "Выберите задание в таблице.",
            "Задания",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
        return null;
    }

    private async Task RunAdminActionAsync(string errorMessage, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                $"{errorMessage} Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static string Shorten(string text) =>
        text.Length <= 60 ? text : text[..60] + "…";

    // Простая форма добавления/редактирования задания; сохранение делает ITaskAdminService.
    private sealed class TaskEditorForm : Form
    {
        private readonly ComboBox _subjectBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        private readonly NumericUpDown _gradeBox = new() { Dock = DockStyle.Fill, Minimum = 1, Maximum = 11 };
        private readonly ComboBox _typeBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        private readonly TextBox _textBox;
        private readonly TextBox _answerBox;
        private readonly TextBox _imageBox;
        private readonly TextBox _solutionBox;
        private readonly TaskDto? _existing;

        public TaskDto Task { get; private set; } = null!;

        public TaskEditorForm(IReadOnlyList<SubjectDto> subjects, TaskDto? existing)
        {
            _existing = existing;
            Text = existing is null ? "Новое задание" : "Редактирование задания";
            Size = new Size(680, 580);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            Padding = new Padding(16);
            Font = new Font("Segoe UI", 10.5F);

            foreach (var subject in subjects)
                _subjectBox.Items.Add(new SubjectOption(subject.Id, subject.Name));
            if (_subjectBox.Items.Count > 0)
                _subjectBox.SelectedIndex = 0;
            if (existing is not null)
            {
                for (var index = 0; index < _subjectBox.Items.Count; index++)
                {
                    if (_subjectBox.Items[index] is SubjectOption option && option.Id == existing.SubjectId)
                    {
                        _subjectBox.SelectedIndex = index;
                        break;
                    }
                }
            }

            _gradeBox.Value = Math.Clamp(existing?.Grade ?? 5, 1, 11);
            _typeBox.Items.AddRange(new object[] { "Краткий ответ", "Развёрнутый ответ", "Тест" });
            _typeBox.SelectedItem = existing?.Type;
            if (_typeBox.SelectedIndex < 0)
                _typeBox.SelectedIndex = 0;

            _textBox = CreateTextBox(existing?.Text, multiline: true);
            _answerBox = CreateTextBox(existing?.Answer, multiline: false);
            _imageBox = CreateTextBox(existing?.ImageName, multiline: false);
            _solutionBox = CreateTextBox(existing?.Solution, multiline: true);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var row = 0; row < 6; row++)
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, row == 3 ? 90 : 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));

            AddRow(layout, 0, "Предмет", _subjectBox);
            AddRow(layout, 1, "Класс", _gradeBox);
            AddRow(layout, 2, "Тип", _typeBox);
            AddRow(layout, 3, "Задание", _textBox);
            AddRow(layout, 4, "Ответ", _answerBox);
            AddRow(layout, 5, "Картинка (файл)", _imageBox);
            AddRow(layout, 6, "Решение", _solutionBox);

            var okButton = CreateButton("Сохранить", Color.FromArgb(0, 140, 163), Color.White);
            var cancelButton = CreateButton("Отмена", Color.White, Color.FromArgb(45, 52, 54));
            cancelButton.DialogResult = DialogResult.Cancel;

            okButton.Click += (_, _) =>
            {
                if (_subjectBox.SelectedItem is not SubjectOption || string.IsNullOrWhiteSpace(_textBox.Text))
                {
                    MessageBox.Show(this, "Выберите предмет и введите текст задания.", "Проверьте данные",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                Task = BuildTask();
                DialogResult = DialogResult.OK;
                Close();
            };

            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            actions.Controls.Add(okButton);
            actions.Controls.Add(cancelButton);
            layout.Controls.Add(actions, 0, 7);
            layout.SetColumnSpan(actions, 2);

            Controls.Add(layout);
            AcceptButton = okButton;
            CancelButton = cancelButton;
        }

        private TaskDto BuildTask()
        {
            var subjectId = (_subjectBox.SelectedItem as SubjectOption)?.Id ?? Guid.Empty;
            return new TaskDto(
                _existing?.Id ?? Guid.NewGuid(),
                subjectId,
                _existing?.TopicId ?? Guid.Empty,
                (int)_gradeBox.Value,
                _typeBox.SelectedItem?.ToString() ?? "Краткий ответ",
                _textBox.Text.Trim(),
                NullIfEmpty(_answerBox.Text),
                NullIfEmpty(_imageBox.Text),
                NullIfEmpty(_solutionBox.Text),
                _existing?.SolutionImageName);
        }

        private static string? NullIfEmpty(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static TextBox CreateTextBox(string? value, bool multiline) => new()
        {
            Dock = DockStyle.Fill,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
            Text = value ?? string.Empty
        };

        private static Button CreateButton(string text, Color backColor, Color foreColor)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                MinimumSize = new Size(130, 38),
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(8, 8, 0, 0),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = backColor == Color.White ? 1 : 0;
            button.FlatAppearance.BorderColor = Color.FromArgb(0, 140, 163);
            return button;
        }

        private static void AddRow(TableLayoutPanel layout, int row, string caption, Control control)
        {
            layout.Controls.Add(new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 140, 163),
                TextAlign = ContentAlignment.MiddleLeft
            }, 0, row);
            layout.Controls.Add(control, 1, row);
        }

        private sealed record SubjectOption(Guid Id, string Name)
        {
            public override string ToString() => Name;
        }
    }

    private static Button CreateActionButton(string text, Color backColor)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(120, 38),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 12, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Color.FromArgb(222, 226, 230),
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 38,
            Font = new Font("Segoe UI", 10F),
            RowTemplate = { Height = 34 }
        };
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Turquoise,
            ForeColor = Color.White,
            SelectionBackColor = Turquoise,
            SelectionForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            Padding = new Padding(6, 0, 0, 0)
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            ForeColor = DarkText,
            SelectionBackColor = Color.FromArgb(204, 232, 238),
            SelectionForeColor = DarkText,
            Padding = new Padding(6, 0, 0, 0)
        };
        return grid;
    }
}