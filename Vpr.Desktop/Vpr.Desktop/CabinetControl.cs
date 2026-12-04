using System.Diagnostics;
using Vpr.Core.Interfaces;

namespace Vpr.Desktop;

public sealed class CabinetControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);
    private static readonly Color CardBackground = Color.FromArgb(235, 245, 247);

    private readonly Guid _userId;
    private readonly IAttemptService _attemptService;
    private readonly Label _statsLabel;
    private readonly DataGridView _grid;

    public CabinetControl(Guid userId, IAttemptService attemptService)
    {
        _userId = userId;
        _attemptService = attemptService ?? throw new ArgumentNullException(nameof(attemptService));
        BackColor = PageBackground;
        Padding = new Padding(28, 22, 28, 16);

        var title = new Label
        {
            Text = "Личный кабинет",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _statsLabel = new Label
        {
            Text = "Загрузка истории...",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
            ForeColor = DarkText,
            BackColor = CardBackground,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            Margin = new Padding(0, 0, 0, 12)
        };

        _grid = CreateGrid();
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Дата", FillWeight = 45 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Балл", FillWeight = 30 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Оценка", FillWeight = 25 });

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
        layout.Controls.Add(_statsLabel, 0, 1);
        layout.Controls.Add(_grid, 0, 2);
        Controls.Add(layout);

        Load += async (_, _) => await LoadAttemptsAsync();
    }

    private async Task LoadAttemptsAsync()
    {
        try
        {
            var attempts = await _attemptService.GetUserAttemptsAsync(_userId);
            if (IsDisposed)
                return;

            _grid.Rows.Clear();
            foreach (var attempt in attempts)
            {
                _grid.Rows.Add(
                    attempt.Date.LocalDateTime.ToString("dd.MM.yyyy HH:mm"),
                    $"{attempt.Score} из {attempt.MaxScore}",
                    GetGrade(attempt.Score, attempt.MaxScore));
            }

            if (attempts.Count == 0)
            {
                _statsLabel.Text = "Завершённых попыток пока нет.";
                return;
            }

            var average = attempts.Average(attempt => attempt.Score);
            _statsLabel.Text = $"Попыток: {attempts.Count}     •     Средний балл: {average:0.0}";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
                _statsLabel.Text = "Не удалось загрузить историю попыток. Проверьте локальную базу данных.";
        }
    }

    // Оценка по доле правильных ответов: от 85% — «5», от 65% — «4», от 40% — «3», ниже — «2».
    private static string GetGrade(int score, int maxScore)
    {
        if (maxScore <= 0)
            return "—";

        var percent = score * 100.0 / maxScore;
        if (percent >= 85) return "5";
        if (percent >= 65) return "4";
        if (percent >= 40) return "3";
        return "2";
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