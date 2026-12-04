using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Vpr.Core.Contracts;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public sealed class VariantBuilderControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);

    private readonly MainForm _host;
    private readonly ITaskRepository _repository;
    private readonly TextBox _nameBox;
    private readonly ComboBox _subjectBox;
    private readonly NumericUpDown _timeBox;
    private readonly DataGridView _grid;
    private readonly Button _saveButton;
    private readonly Button _exportButton;
    private readonly Label _infoLabel;

    private IReadOnlyList<TaskDto> _allTasks = Array.Empty<TaskDto>();

    public VariantBuilderControl(MainForm host, ITaskRepository repository)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        BackColor = PageBackground;
        Padding = new Padding(28, 22, 28, 16);

        var title = new Label
        {
            Text = "Конструктор вариантов",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _nameBox = new TextBox
        {
            Width = 240,
            Font = new Font("Segoe UI", 10.5F),
            ForeColor = DarkText,
            Margin = new Padding(8, 2, 20, 2),
            PlaceholderText = "Название варианта",
            AccessibleName = "Название варианта"
        };

        _subjectBox = new ComboBox
        {
            Width = 200,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10.5F),
            BackColor = Color.White,
            ForeColor = DarkText,
            Margin = new Padding(8, 2, 20, 2),
            AccessibleName = "Предмет"
        };
        _subjectBox.SelectedIndexChanged += SubjectBox_SelectedIndexChanged;

        _timeBox = new NumericUpDown
        {
            Width = 70,
            Minimum = 5,
            Maximum = 240,
            Value = 45,
            Font = new Font("Segoe UI", 10.5F),
            Margin = new Padding(8, 2, 20, 2),
            AccessibleName = "Лимит времени, минут"
        };

        var parameters = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            WrapContents = false,
            BackColor = PageBackground,
            Padding = new Padding(0, 6, 0, 8)
        };
        parameters.Controls.Add(CreateFieldLabel("Название"));
        parameters.Controls.Add(_nameBox);
        parameters.Controls.Add(CreateFieldLabel("Предмет"));
        parameters.Controls.Add(_subjectBox);
        parameters.Controls.Add(CreateFieldLabel("Лимит, мин"));
        parameters.Controls.Add(_timeBox);

        _grid = CreateGrid();
        _grid.ReadOnly = false;
        _grid.Columns.Add(new DataGridViewCheckBoxColumn
        {
            HeaderText = "Выбрать",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 90
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Класс",
            ReadOnly = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Width = 80
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Тип",
            ReadOnly = true,
            FillWeight = 20
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Задание",
            ReadOnly = true,
            FillWeight = 80
        });
        // Галочка фиксируется сразу после клика, а не после ухода из ячейки.
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty)
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        };
        _grid.CellValueChanged += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == 0)
                UpdateInfo();
        };

        _saveButton = new Button
        {
            Text = "Сохранить вариант",
            AutoSize = true,
            MinimumSize = new Size(180, 40),
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = Turquoise,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 20, 0),
            Cursor = Cursors.Hand
        };
        _saveButton.FlatAppearance.BorderSize = 0;
        _saveButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 168, 196);
        _saveButton.Click += SaveButton_Click;

        _exportButton = new Button
        {
            Text = "Экспорт в файл",
            AutoSize = true,
            MinimumSize = new Size(160, 40),
            Font = new Font("Segoe UI Semibold", 10),
            BackColor = Color.White,
            ForeColor = Turquoise,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 20, 0),
            Cursor = Cursors.Hand,
            AccessibleName = "Экспорт выбранных заданий в файл"
        };
        _exportButton.FlatAppearance.BorderColor = Turquoise;
        _exportButton.FlatAppearance.BorderSize = 1;
        _exportButton.Click += ExportButton_Click;

        _infoLabel = new Label
        {
            Text = "Загрузка каталога...",
            AutoSize = true,
            Font = new Font("Segoe UI", 11),
            ForeColor = DarkText,
            Margin = new Padding(0, 10, 0, 0)
        };

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            WrapContents = false,
            BackColor = PageBackground,
            Padding = new Padding(0, 8, 0, 0)
        };
        bottom.Controls.Add(_saveButton);
        bottom.Controls.Add(_exportButton);
        bottom.Controls.Add(_infoLabel);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = PageBackground,
            ColumnCount = 1,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(parameters, 0, 1);
        layout.Controls.Add(_grid, 0, 2);
        layout.Controls.Add(bottom, 0, 3);
        Controls.Add(layout);

        Load += async (_, _) => await LoadCatalogAsync();

        MaiTheme.ApplyMaiStyle(this);
    }

    private async Task LoadCatalogAsync()
    {
        try
        {
            var subjectsTask = _repository.GetSubjectsAsync();
            var tasksTask = _repository.GetTasksAsync(new TaskFilter());
            await Task.WhenAll(subjectsTask, tasksTask);

            if (IsDisposed)
                return;

            var subjects = await subjectsTask;
            _allTasks = await tasksTask;

            _subjectBox.Items.Clear();
            foreach (var subject in subjects)
                _subjectBox.Items.Add(new SubjectOption(subject.Id, subject.Name));

            if (_subjectBox.Items.Count > 0)
                _subjectBox.SelectedIndex = 0; // вызовет SubjectBox_SelectedIndexChanged
            else
                _infoLabel.Text = "В базе нет предметов.";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
                _infoLabel.Text = "Не удалось загрузить каталог. Проверьте локальную базу данных.";
        }
    }

    // У варианта один предмет, поэтому при смене предмета список заданий и галочки сбрасываются.
    private void SubjectBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_subjectBox.SelectedItem is SubjectOption subject)
            RenderTasks(subject.Id);
    }

    private void RenderTasks(Guid subjectId)
    {
        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var task in _allTasks.Where(item => item.SubjectId == subjectId))
        {
            var index = _grid.Rows.Add(false, task.Grade, task.Type, task.Text);
            _grid.Rows[index].Tag = task.Id;
        }
        _grid.ResumeLayout();
        UpdateInfo();
    }

    private List<Guid> GetSelectedTaskIds()
    {
        return _grid.Rows
            .Cast<DataGridViewRow>()
            .Where(row => row.Cells[0].Value is true && row.Tag is Guid)
            .Select(row => (Guid)row.Tag!)
            .ToList();
    }

    private void UpdateInfo()
    {
        _infoLabel.Text = $"Выбрано заданий: {GetSelectedTaskIds().Count}";
    }

    private async void SaveButton_Click(object? sender, EventArgs e)
    {
        var name = _nameBox.Text.Trim();
        if (name.Length == 0)
        {
            Warn("Введите название варианта.");
            _nameBox.Focus();
            return;
        }

        if (_subjectBox.SelectedItem is not SubjectOption subject)
        {
            Warn("Выберите предмет.");
            return;
        }

        var taskIds = GetSelectedTaskIds();
        if (taskIds.Count == 0)
        {
            Warn("Отметьте галочками хотя бы одно задание.");
            return;
        }

        if (_host.AuthenticatedUserId is not Guid userId)
            return;

        _saveButton.Enabled = false;
        try
        {
            var variantId = await _host.VariantService.CreateDraftAsync(
                name,
                subject.Id,
                userId.ToString(),
                (int)_timeBox.Value);
            await _host.VariantService.SaveVariantTasksAsync(variantId, taskIds);
            await _host.VariantService.PublishVariantAsync(variantId);

            MessageBox.Show(
                this,
                $"Вариант «{name}» сохранён. Заданий: {taskIds.Count}.",
                "Готово",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            _nameBox.Clear();
            RenderTasks(subject.Id);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось сохранить вариант. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _saveButton.Enabled = true;
        }
    }

    // Экспорт собранного варианта в JSON-файл через диалог сохранения.
    private void ExportButton_Click(object? sender, EventArgs e)
    {
        if (_subjectBox.SelectedItem is not SubjectOption subject)
        {
            Warn("Выберите предмет.");
            return;
        }

        var selectedIds = GetSelectedTaskIds();
        if (selectedIds.Count == 0)
        {
            Warn("Отметьте галочками хотя бы одно задание для экспорта.");
            return;
        }

        var name = _nameBox.Text.Trim();
        if (name.Length == 0)
            name = $"Вариант ВПР {subject.Name}";

        using var dialog = new SaveFileDialog
        {
            Title = "Экспорт варианта в файл",
            Filter = "Файл варианта ВПР (*.vpr)|*.vpr|JSON-файл (*.json)|*.json|Все файлы (*.*)|*.*",
            FileName = MakeSafeFileName(name) + ".vpr",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            AddExtension = true,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            var tasks = _allTasks
                .Where(task => selectedIds.Contains(task.Id))
                .OrderBy(task => task.Grade)
                .ThenBy(task => task.Text)
                .Select(task => new
                {
                    task.Id,
                    task.Grade,
                    task.Type,
                    task.Text,
                    task.Answer,
                    task.ImageName,
                    task.Solution,
                    task.SolutionImageName
                })
                .ToList();

            var payload = new
            {
                Name = name,
                Subject = subject.Name,
                TimeLimit = (int)_timeBox.Value,
                CreatedBy = _host.AuthenticatedUserId?.ToString() ?? "teacher",
                ExportedAt = DateTimeOffset.Now,
                TaskCount = tasks.Count,
                Tasks = tasks
            };

            var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            File.WriteAllText(dialog.FileName, json, new UTF8Encoding(false));

            MessageBox.Show(
                this,
                $"Вариант «{name}» экспортирован.{Environment.NewLine}Файл: {dialog.FileName}",
                "Экспорт завершён",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось сохранить файл варианта.",
                "Ошибка экспорта",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new StringBuilder(value.Length);
        foreach (var symbol in value)
            builder.Append(invalid.Contains(symbol) ? '_' : symbol);

        var result = builder.ToString().Trim();
        return result.Length == 0 ? "variant" : result;
    }

    private void Warn(string message)
    {
        MessageBox.Show(
            this,
            message,
            "Проверьте данные",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }

    private static Label CreateFieldLabel(string text)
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

    private sealed record SubjectOption(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }
}