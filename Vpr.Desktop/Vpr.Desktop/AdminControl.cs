using System.Diagnostics;
using Vpr.Core.Contracts;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public sealed class AdminControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);

    private readonly ITaskRepository _repository;
    private readonly DataGridView _grid;
    private readonly Label _statusLabel;

    public AdminControl(ITaskRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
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

        var btnAdd = CreateActionButton("Добавить", Turquoise);
        var btnEdit = CreateActionButton("Изменить", Turquoise);
        var btnDelete = CreateActionButton("Удалить", DarkText);
        btnAdd.Click += (_, _) => ShowStub("Добавить");
        btnEdit.Click += (_, _) => ShowStub("Изменить");
        btnDelete.Click += (_, _) => ShowStub("Удалить");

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
            WrapContents = true,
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
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(buttons, 0, 1);
        layout.Controls.Add(_grid, 0, 2);
        Controls.Add(layout);

        Load += async (_, _) => await LoadTasksAsync();
    }

    private async Task LoadTasksAsync()
    {
        MaiTheme.SetLoadingState(this, true, "Загрузка базы заданий...");
        try
        {
            var subjectsTask = _repository.GetSubjectsAsync();
            var tasksTask = _repository.GetTasksAsync(new TaskFilter());
            await Task.WhenAll(subjectsTask, tasksTask);

            if (IsDisposed) return;

            var subjectNames = (await subjectsTask).ToDictionary(subject => subject.Id, subject => subject.Name);
            var tasks = await tasksTask;

            _grid.Rows.Clear();
            foreach (var task in tasks)
            {
                var subjectName = subjectNames.TryGetValue(task.SubjectId, out var name) ? name : "—";
                var index = _grid.Rows.Add(subjectName, task.Grade, task.Type, task.Text, task.Answer ?? string.Empty);
                _grid.Rows[index].Tag = task.Id;
            }

            _statusLabel.ForeColor = DarkText;
            _statusLabel.Text = $"Заданий: {tasks.Count}";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
            {
                MaiTheme.SetLoadingState(this, false);
                if (MaiTheme.ShowErrorModal($"Не удалось загрузить задания:\n{ex.Message}"))
                    await LoadTasksAsync();
            }
        }
        finally
        {
            if (!IsDisposed) MaiTheme.SetLoadingState(this, false);
        }
    }


    private void ShowStub(string action)
    {
        MessageBox.Show(
            this,
            $"Действие «{action}» пока не реализовано.",
            "В разработке",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private static Button CreateActionButton(string text, Color backColor)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(120, 42), // Было 38 — ставим 42 по общему стандарту
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(0, 0, 12, 6),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        if (backColor == Turquoise)
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 168, 196);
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