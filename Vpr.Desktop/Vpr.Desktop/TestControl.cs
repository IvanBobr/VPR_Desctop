namespace Vpr.Desktop;

public sealed class TestControl : UserControl
{
    private readonly MainForm _host;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Label _remainingTimeLabel;
    private readonly TextBox _answerTextBox;
    private readonly Button _finishButton;
    private int _remainingSeconds = 5 * 60;
    private bool _isFinished;

    public TestControl(MainForm host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        _remainingTimeLabel = new Label
        {
            Text = FormatRemainingTime(),
            AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var questionLabel = new Label
        {
            Text = "Вопрос 1: ...",
            AutoSize = true,
            Font = new Font("Segoe UI", 16),
            MaximumSize = new Size(700, 0)
        };

        _answerTextBox = new TextBox
        {
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 12),
            AccessibleName = "Ответ"
        };

        _finishButton = new Button
        {
            Text = "Завершить тест",
            AutoSize = true,
            Anchor = AnchorStyles.Right
        };
        _finishButton.Click += FinishButton_Click;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(24)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_remainingTimeLabel, 1, 0);
        layout.Controls.Add(questionLabel, 0, 1);
        layout.SetColumnSpan(questionLabel, 2);
        layout.Controls.Add(_answerTextBox, 0, 2);
        layout.SetColumnSpan(_answerTextBox, 2);
        layout.Controls.Add(_finishButton, 1, 3);

        Controls.Add(layout);

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += Timer_Tick;
        Load += (_, _) => _timer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        _remainingSeconds--;
        _remainingTimeLabel.Text = FormatRemainingTime();

        if (_remainingSeconds > 0)
            return;

        _timer.Stop();
        _isFinished = true;
        _answerTextBox.Enabled = false;
        _finishButton.Enabled = false;

        MessageBox.Show(
            this,
            "Время вышло!",
            "Тест завершен",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    private void FinishButton_Click(object? sender, EventArgs e)
    {
        if (_isFinished)
            return;

        _isFinished = true;
        _timer.Stop();

        MessageBox.Show(
            this,
            "Тест завершен",
            "Тест завершен",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        _host.ShowScreen(new CatalogControl(_host.Repository));
    }

    private string FormatRemainingTime()
    {
        var minutes = _remainingSeconds / 60;
        var seconds = _remainingSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }
}
