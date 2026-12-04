using System.Diagnostics;

namespace Vpr.Desktop;

public sealed class CabinetControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color PageBackground = Color.FromArgb(244, 246, 249);
    private static readonly Color CardBackground = Color.FromArgb(235, 245, 247);

    private readonly MainForm _host;
    private readonly Guid _userId;
    private readonly Label _statsLabel;
    private readonly Label _variantsTitle;
    private readonly DataGridView _variantsGrid;
    private readonly DataGridView _historyGrid;

    public CabinetControl(MainForm host, Guid userId)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _userId = userId;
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

        // Варианты, созданные учителями, с кнопкой «Пройти».
        _variantsTitle = CreateSectionLabel("Варианты от учителя");
        _variantsGrid = CreateGrid();
        _variantsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Название", FillWeight = 40 });
        _variantsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Предмет", FillWeight = 22 });
        _variantsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Заданий", FillWeight = 12 });
        _variantsGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Время, мин", FillWeight = 14 });
        _variantsGrid.Columns.Add(new DataGridViewButtonColumn
        {
            HeaderText = string.Empty,
            Text = "Пройти",
            UseColumnTextForButtonValue = true,
            FlatStyle = FlatStyle.Flat,
            FillWeight = 16,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Turquoise,
                ForeColor = Color.White,
                SelectionBackColor = Turquoise,
                SelectionForeColor = Color.White,
                Alignment = DataGridViewContentAlignment.MiddleCenter
            }
        });
        _variantsGrid.CellContentClick += VariantsGrid_CellContentClick;

        // История завершённых попыток.
        var historyTitle = CreateSectionLabel("История попыток");
        _historyGrid = CreateGrid();
        _historyGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Дата", FillWeight = 28 });
        _historyGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Вариант", FillWeight = 36 });
        _historyGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Балл", FillWeight = 18 });
        _historyGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Оценка", FillWeight = 18 });

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = PageBackground,
            ColumnCount = 1,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 170));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_statsLabel, 0, 1);
        layout.Controls.Add(_variantsTitle, 0, 2);
        layout.Controls.Add(_variantsGrid, 0, 3);
        layout.Controls.Add(historyTitle, 0, 4);
        layout.Controls.Add(_historyGrid, 0, 5);
        Controls.Add(layout);

        Load += async (_, _) => await Task.WhenAll(LoadVariantsAsync(), LoadAttemptsAsync());
    }

    private async Task LoadVariantsAsync()
    {
        try
        {
            var variants = await _host.Repository.GetCustomVariantsAsync();
            if (IsDisposed)
                return;

            _variantsGrid.Rows.Clear();
            foreach (var variant in variants)
            {
                var index = _variantsGrid.Rows.Add(
                    variant.Name,
                    variant.SubjectName,
                    variant.TaskCount,
                    variant.TimeLimit);
                _variantsGrid.Rows[index].Tag = variant.Id;
            }

            _variantsTitle.Text = variants.Count == 0
                ? "Варианты от учителя: пока нет"
                : "Варианты от учителя";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
                _variantsTitle.Text = "Не удалось загрузить варианты. Проверьте локальную базу данных.";
        }
    }

    private async void VariantsGrid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _variantsGrid.Columns[e.ColumnIndex] is not DataGridViewButtonColumn)
            return;

        var row = _variantsGrid.Rows[e.RowIndex];
        if (row.Tag is not Guid variantId)
            return;

        // Лимит времени берём из колонки «Время, мин»; по умолчанию 45 минут.
        var timeLimit = int.TryParse(row.Cells[3].Value?.ToString(), out var minutes) ? minutes : 45;

        _variantsGrid.Enabled = false;
        try
        {
            await _host.OpenVariantAsync(variantId, timeLimit);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось открыть вариант. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _variantsGrid.Enabled = true;
        }
    }

    private async Task LoadAttemptsAsync()
    {
        try
        {
            var attempts = await _host.AttemptService.GetUserAttemptsAsync(_userId);
            if (IsDisposed)
                return;

            _historyGrid.Rows.Clear();
            foreach (var attempt in attempts)
            {
                _historyGrid.Rows.Add(
                    attempt.Date.LocalDateTime.ToString("dd.MM.yyyy HH:mm"),
                    attempt.VariantName,
                    $"{attempt.Score} из {attempt.MaxScore}",
                    attempt.MaxScore > 0 ? GetGrade(attempt.Score, attempt.MaxScore).ToString() : "—");
            }

            if (attempts.Count == 0)
            {
                _statsLabel.Text = "Завершённых попыток пока нет.";
                return;
            }

            // Сырые баллы нельзя усреднять: у попыток разный максимум.
            // Считаем среднюю долю правильных ответов и среднюю оценку
            // по попыткам, у которых известен максимум.
            var measurable = attempts.Where(attempt => attempt.MaxScore > 0).ToList();
            if (measurable.Count == 0)
            {
                _statsLabel.Text = $"Попыток: {attempts.Count}";
                return;
            }

            var averagePercent = measurable.Average(attempt => attempt.Score * 100.0 / attempt.MaxScore);
            var averageGrade = measurable.Average(attempt => GetGrade(attempt.Score, attempt.MaxScore));
            _statsLabel.Text =
                $"Попыток: {attempts.Count}     •     Средний результат: {averagePercent:0}%     •     Средняя оценка: {averageGrade:0.0}";
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            if (!IsDisposed)
                _statsLabel.Text = "Не удалось загрузить историю попыток. Проверьте локальную базу данных.";
        }
    }

    // Оценка по доле правильных ответов: от 85% — 5, от 65% — 4, от 40% — 3, ниже — 2.
    private static int GetGrade(int score, int maxScore)
    {
        var percent = score * 100.0 / maxScore;
        if (percent >= 85) return 5;
        if (percent >= 65) return 4;
        if (percent >= 40) return 3;
        return 2;
    }

    private static Label CreateSectionLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 12, FontStyle.Bold),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleLeft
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
}