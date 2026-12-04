using Vpr.Core.Interfaces;
using Vpr.Core.Models;

namespace Vpr.Desktop;

public enum TestMode
{
    Exam,
    Training
}

public sealed class TestControl : UserControl
{
    private static readonly Color Turquoise = Color.FromArgb(0, 140, 163);
    private static readonly Color DarkText = Color.FromArgb(45, 52, 54);
    private static readonly Color LightGray = Color.FromArgb(240, 243, 245);
    private static readonly Color CardBackground = Color.FromArgb(245, 246, 248);
    private static readonly Color BannerText = Color.FromArgb(220, 245, 250);
    private static readonly TimeSpan TestDuration = TimeSpan.FromMinutes(45);

    private readonly MainForm _host;
    private readonly Guid _userId;
    private readonly Guid _variantId;
    private readonly List<TaskDto> _tasks;
    public IAttemptService AttemptService { get; }

    private readonly string[] _answers;
    private readonly List<Button> _navigationButtons = new();
    private readonly System.Windows.Forms.Timer _timer;
    private readonly System.Windows.Forms.Timer _autoSaveTimer;
    private readonly Label _timerLabel;
    private readonly Label _questionNumberLabel;
    private readonly RichTextBox _questionTextBox;
    private readonly PictureBox _taskImageBox;
    private readonly TextBox _answerTextBox;
    private readonly Button _nextButton;
    private readonly Button _saveAnswerButton;
    private readonly Button _showSolutionButton;
    private readonly Panel _solutionPanel;
    private readonly RichTextBox _solutionTextBox;
    private readonly Label _saveStatusLabel;

    private int _currentQuestionIndex;
    private int _remainingSeconds = (int)TestDuration.TotalSeconds;
    private Guid? _attemptId;
    private bool _isFinished;
    private bool _isFinishing;
    private bool _isTransitioning;
    private bool _timeoutPending;
    private bool _attemptCompleted;

    public TestControl(
        MainForm host,
        Guid userId,
        Guid variantId,
        List<TaskDto> tasks,
        IAttemptService attemptService,
        TestMode mode,
        int timeLimitMinutes = 45)

    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _userId = userId;
        _variantId = variantId != Guid.Empty
            ? variantId
            : throw new ArgumentException("ID варианта не может быть пустым.", nameof(variantId));
        _tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
        if (_tasks.Count == 0)
            throw new ArgumentException("Для теста требуется хотя бы одно задание.", nameof(tasks));

        AttemptService = attemptService ?? throw new ArgumentNullException(nameof(attemptService));
        Mode = mode;
        _remainingSeconds = Math.Max(1, timeLimitMinutes) * 60;
        _answers = new string[_tasks.Count];
        Dock = DockStyle.Fill;
        BackColor = Color.White;

        _timerLabel = new Label
        {
            Text = FormatRemainingTime(),
            AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleRight
        };

        _questionNumberLabel = new Label
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _questionTextBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = CardBackground,
            ForeColor = DarkText,
            Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold),
            Margin = new Padding(0),
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            AccessibleName = "Текст задания"
        };

        _taskImageBox = new PictureBox
        {
            Dock = DockStyle.Fill,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = CardBackground,
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 12, 0, 0),
            AccessibleName = "Иллюстрация к заданию"
        };

        _answerTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 14),
            AccessibleName = "Ответ"
        };

        _solutionTextBox = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            ForeColor = DarkText,
            Font = new Font("Segoe UI", 10.5F),
            ScrollBars = RichTextBoxScrollBars.Vertical,
            DetectUrls = false,
            AccessibleName = "Правильный ответ и решение"
        };
        _solutionPanel = CreateSolutionPanel();
        _saveStatusLabel = new Label
        {
            Text = string.Empty,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true
        };

        _nextButton = CreateActionButton("Далее", 120);
        _saveAnswerButton = CreateActionButton("Сохранить ответ", 125);
        _showSolutionButton = CreateActionButton("Показать решение", 132);
        _showSolutionButton.Visible = Mode == TestMode.Training;
        _nextButton.Click += NextButton_Click;
        _saveAnswerButton.Click += SaveAnswerButton_Click;
        _showSolutionButton.Click += ShowSolutionButton_Click;

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.Controls.Add(CreateBanner(), 0, 0);
        rootLayout.Controls.Add(CreateWorkArea(), 1, 0);
        Controls.Add(rootLayout);

        _timer = new System.Windows.Forms.Timer { Interval = 1000 };
        _timer.Tick += Timer_Tick;
        _autoSaveTimer = new System.Windows.Forms.Timer { Interval = 30_000 };
        _autoSaveTimer.Tick += AutoSaveTimer_Tick;
        Load += async (_, _) => await StartAttemptAsync();
        VisibleChanged += (_, _) =>
        {
            if (!Visible)
            {
                _timer.Stop();
                _autoSaveTimer.Stop();
            }
        };

        SetInputEnabled(false);
        ShowCurrentQuestion();

        MaiTheme.ApplyMaiStyle(this);
    }

    public TestMode Mode { get; }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
            _autoSaveTimer.Stop();
            _autoSaveTimer.Dispose();
            _taskImageBox.Image?.Dispose();
        }

        base.Dispose(disposing);
    }

    private Control CreateBanner()
    {
        var banner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Turquoise,
            Padding = new Padding(34, 42, 30, 26)
        };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Turquoise,
            ColumnCount = 1,
            RowCount = 3
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 10));

        var brand = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Turquoise
        };
        brand.Controls.Add(new Label
        {
            Text = "ВПР",
            AutoSize = true,
            Font = new Font("Segoe UI", 36, FontStyle.Bold),
            ForeColor = BannerText,
            Margin = new Padding(0, 0, 0, 0)
        });
        brand.Controls.Add(new Label
        {
            Text = Mode == TestMode.Exam ? "Экзамен" : "Тренировка",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 18, FontStyle.Bold),
            ForeColor = BannerText,
            Margin = new Padding(4, 0, 0, 0)
        });

        var instructions = new Label
        {
            Text = (Mode == TestMode.Exam ? "Экзаменационная работа\n\n" : "Тренировочная работа\n\n") +
                   $"• На выполнение даётся {_remainingSeconds / 60} минут.\n" +
                   $"• Работа включает {_tasks.Count} заданий.\n" +
                   "• Калькулятором пользоваться нельзя.\n\n" +
                   "Ответы можно менять до завершения теста.",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 11),
            ForeColor = BannerText,
            AutoEllipsis = true
        };

        var footer = new Label
        {
            Text = "Учебный тренажёр ВПР",
            Dock = DockStyle.Bottom,
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            ForeColor = BannerText,
            TextAlign = ContentAlignment.BottomLeft
        };

        layout.Controls.Add(brand, 0, 0);
        layout.Controls.Add(instructions, 0, 1);
        layout.Controls.Add(footer, 0, 2);
        banner.Controls.Add(layout);
        return banner;
    }

    private Control CreateWorkArea()
    {
        var workArea = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(28, 20, 20, 18)
        };
        workArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        workArea.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        var headerTitle = new Label
        {
            Text = Mode == TestMode.Exam ? "Экзаменационная работа" : "Тренировочная работа",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var timerBlock = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Margin = new Padding(8, 0, 0, 0)
        };
        timerBlock.Controls.Add(new Label
        {
            Text = "Осталось времени",
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(112, 128, 144),
            Margin = new Padding(0)
        });
        timerBlock.Controls.Add(_timerLabel);

        header.Controls.Add(headerTitle, 0, 0);
        header.Controls.Add(timerBlock, 1, 0);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 12, 0, 0)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

        var questionAndAnswer = CreateQuestionAndAnswerArea();
        var navigation = CreateNavigationPanel();
        body.Controls.Add(questionAndAnswer, 0, 0);
        body.Controls.Add(navigation, 1, 0);

        workArea.Controls.Add(header, 0, 0);
        workArea.Controls.Add(body, 0, 1);
        return workArea;
    }

    private Control CreateQuestionAndAnswerArea()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(0, 0, 20, 0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));

        var questionCard = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = CardBackground,
            Padding = new Padding(20),
            Margin = new Padding(0, 0, 0, 18)
        };
        questionCard.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        questionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        questionCard.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        questionCard.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        var questionContent = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        questionContent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        questionContent.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        questionContent.RowStyles.Add(new RowStyle(SizeType.Percent, 0));
        questionContent.Controls.Add(_questionTextBox, 0, 0);
        questionContent.Controls.Add(_taskImageBox, 0, 1);
        questionCard.Controls.Add(_questionNumberLabel, 0, 0);
        questionCard.Controls.Add(questionContent, 0, 1);
        questionCard.Controls.Add(_solutionPanel, 0, 2);

        var answerPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 0, 8)
        };
        answerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        answerPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        answerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        answerPanel.Controls.Add(new Label
        {
            Text = "Ваш ответ",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            ForeColor = DarkText,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        answerPanel.Controls.Add(_answerTextBox, 0, 1);

        var buttonPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0)
        };
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 405));
        buttonPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        buttonPanel.Controls.Add(_saveStatusLabel, 0, 0);

        var actionButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoScroll = true,
            Margin = new Padding(0)
        };
        actionButtons.Controls.Add(_nextButton);
        actionButtons.Controls.Add(_saveAnswerButton);
        actionButtons.Controls.Add(_showSolutionButton);
        buttonPanel.Controls.Add(actionButtons, 1, 0);

        layout.Controls.Add(questionCard, 0, 0);
        layout.Controls.Add(answerPanel, 0, 1);
        layout.Controls.Add(buttonPanel, 0, 2);
        return layout;
    }

    private Panel CreateSolutionPanel()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(10),
            Visible = false
        };
        panel.Paint += (_, e) =>
        {
            var bounds = panel.ClientRectangle;
            bounds.Width--;
            bounds.Height--;
            using var pen = new Pen(Turquoise, 2);
            e.Graphics.DrawRectangle(pen, bounds);
        };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label
        {
            Text = "Правильный ответ и решение",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        layout.Controls.Add(_solutionTextBox, 0, 1);
        panel.Controls.Add(layout);
        return panel;
    }

    private static Button CreateActionButton(string text, int width)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(width, 46),
            Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
            BackColor = Turquoise,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0)
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 168, 196);
        return button;
    }

    private Control CreateNavigationPanel()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(4, 0, 0, 0)
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(new Label
        {
            Text = "ЗАДАНИЯ",
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold),
            ForeColor = Turquoise,
            TextAlign = ContentAlignment.MiddleCenter
        }, 0, 0);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Anchor = AnchorStyles.Top,
            Margin = new Padding(0)
        };

        for (var index = 0; index < _tasks.Count; index++)
        {
            var button = new Button
            {
                Text = (index + 1).ToString(),
                Size = new Size(46, 46),
                Margin = new Padding(4, 6, 4, 6),
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Tag = index,
                AccessibleName = $"Перейти к заданию {index + 1}"
            };
            button.FlatAppearance.BorderSize = 1;
            button.Click += NavigationButton_Click;
            _navigationButtons.Add(button);
            buttons.Controls.Add(button);
        }

        panel.Controls.Add(buttons, 0, 1);
        return panel;
    }

    private async void NavigationButton_Click(object? sender, EventArgs e)
    {
        if (sender is not Button { Tag: int questionIndex })
            return;

        if (_isFinished)
        {
            _currentQuestionIndex = questionIndex;
            ShowCurrentQuestion();
            return;
        }

        if (_isFinishing || _isTransitioning)
            return;

        await SaveAndNavigateAsync(questionIndex);
    }

    private async void NextButton_Click(object? sender, EventArgs e)
    {
        if (_isFinished)
        {
            _host.ShowScreen(new CatalogControl(_host, _host.Repository));
            return;
        }

        if (_isFinishing || _isTransitioning || _attemptId is null)
            return;

        _isTransitioning = true;
        SetInputEnabled(false);
        try
        {
            var answerSaved = await SaveCurrentAnswerAsync();
            if (_timeoutPending)
            {
                await FinishTestAsync(timedOut: true, answerAlreadySaved: answerSaved);
                return;
            }

            if (!answerSaved)
                return;

            if (_currentQuestionIndex < _tasks.Count - 1)
            {
                _currentQuestionIndex++;
                ShowCurrentQuestion();
                return;
            }

            await FinishTestAsync(timedOut: false, answerAlreadySaved: true);
        }
        finally
        {
            _isTransitioning = false;
            if (!_isFinished && !IsDisposed)
                SetInputEnabled(true);
        }
    }

    private async void SaveAnswerButton_Click(object? sender, EventArgs e)
    {
        if (_isFinished || _isFinishing || _isTransitioning || _attemptId is null)
            return;

        _isTransitioning = true;
        _saveStatusLabel.Text = string.Empty;
        SetInputEnabled(false);
        try
        {
            var answerSaved = await SaveCurrentAnswerAsync();
            if (_timeoutPending)
            {
                await FinishTestAsync(timedOut: true, answerAlreadySaved: answerSaved);
                return;
            }

            if (answerSaved)
                _saveStatusLabel.Text = "Ответ сохранён";
        }
        finally
        {
            _isTransitioning = false;
            if (!_isFinished && !IsDisposed)
                SetInputEnabled(true);
        }
    }

    private void ShowSolutionButton_Click(object? sender, EventArgs e)
    {
        if (Mode == TestMode.Exam && !_attemptCompleted)
            return;

        var task = _tasks[_currentQuestionIndex];
        var solution = string.IsNullOrWhiteSpace(task.Answer)
            ? "Правильный ответ не задан."
            : $"Правильный ответ: {task.Answer}";
        if (!string.IsNullOrWhiteSpace(task.Solution))
            solution += $"{Environment.NewLine}{Environment.NewLine}{task.Solution}";

        _solutionTextBox.Text = solution;
        if (_solutionPanel.Parent is TableLayoutPanel questionCard)
        {
            var row = questionCard.GetRow(_solutionPanel);
            questionCard.RowStyles[row].Height = 120;
        }
        _solutionPanel.Visible = true;
        _showSolutionButton.Visible = false;
    }

    private async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_isFinished || _isFinishing || _timeoutPending)
            return;

        _remainingSeconds = Math.Max(0, _remainingSeconds - 1);
        _timerLabel.Text = FormatRemainingTime();
        _timerLabel.ForeColor = _remainingSeconds < 300 ? Color.Red : DarkText;
        if (_remainingSeconds == 0)
        {
            _timer.Stop();
            _timeoutPending = true;
            if (!_isTransitioning)
                await FinishTestAsync(timedOut: true);
        }
    }

    private void ShowCurrentQuestion()
    {
        _questionNumberLabel.Text = $"Задание {_currentQuestionIndex + 1} из {_tasks.Count}";
        var currentTask = _tasks[_currentQuestionIndex];
        _questionTextBox.Text = currentTask.Text;
        var previousImage = _taskImageBox.Image;
        _taskImageBox.Image = TaskImageLoader.TryLoad(currentTask.ImageName);
        previousImage?.Dispose();
        if (_questionTextBox.Parent is TableLayoutPanel questionContent)
        {
            var hasImage = _taskImageBox.Image is not null;
            questionContent.RowStyles[0].SizeType = SizeType.Percent;
            questionContent.RowStyles[0].Height = hasImage ? 35 : 100;
            questionContent.RowStyles[1].SizeType = hasImage ? SizeType.Percent : SizeType.Absolute;
            questionContent.RowStyles[1].Height = hasImage ? 65 : 0;
            _taskImageBox.Visible = hasImage;
        }
        _answerTextBox.Text = _answers[_currentQuestionIndex];
        _saveStatusLabel.Text = string.Empty;
        _showSolutionButton.Visible = Mode == TestMode.Training || _attemptCompleted;
        if (!_isFinished)
        {
            _nextButton.Text = _currentQuestionIndex == _tasks.Count - 1
                ? "Завершить тест"
                : "Далее";
        }
        _solutionPanel.Visible = false;
        if (_solutionPanel.Parent is TableLayoutPanel questionCard)
        {
            var row = questionCard.GetRow(_solutionPanel);
            questionCard.RowStyles[row].Height = 0;
        }

        for (var index = 0; index < _tasks.Count; index++)
        {
            var button = _navigationButtons[index];
            if (index == _currentQuestionIndex)
            {
                button.BackColor = Turquoise;
                button.ForeColor = Color.White;
            }
            else if (!string.IsNullOrWhiteSpace(_answers[index]))
            {
                button.BackColor = Color.FromArgb(200, 214, 214);
                button.ForeColor = DarkText;
            }
            else
            {
                button.BackColor = LightGray;
                button.ForeColor = Color.Gray;
            }
        }
    }

    private async Task<bool> SaveCurrentAnswerAsync()
    {
        _answers[_currentQuestionIndex] = _answerTextBox.Text;

        if (_attemptId is not Guid attemptId)
            return false;

        try
        {
            await AttemptService.SaveAnswerAsync(
                attemptId,
                _tasks[_currentQuestionIndex].Id,
                _answerTextBox.Text);
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось сохранить ответ. Проверьте локальную базу данных и повторите попытку.",
                "Ошибка сохранения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return false;
        }
    }

    private async Task StartAttemptAsync()
    {
        try
        {
            _attemptId = await AttemptService.StartAttemptAsync(_userId, _variantId);

            // Пустые ответы на все задания фиксируют в базе, из скольких заданий
            // состоит попытка (нужно для максимума баллов в кабинете).
            foreach (var task in _tasks)
                await AttemptService.SaveAnswerAsync(_attemptId.Value, task.Id, string.Empty);

            SetInputEnabled(true);
            _timer.Start();
            _autoSaveTimer.Start();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _isFinished = true;
            MessageBox.Show(
                this,
                "Не удалось начать попытку. Проверьте локальную базу данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private async Task SaveAndNavigateAsync(int questionIndex)
    {
        _isTransitioning = true;
        SetInputEnabled(false);
        try
        {
            var answerSaved = await SaveCurrentAnswerAsync();
            if (_timeoutPending)
            {
                await FinishTestAsync(timedOut: true, answerAlreadySaved: answerSaved);
                return;
            }

            if (!answerSaved)
                return;

            _currentQuestionIndex = questionIndex;
            ShowCurrentQuestion();
        }
        finally
        {
            _isTransitioning = false;
            if (!_isFinished && !IsDisposed)
                SetInputEnabled(true);
        }
    }

    private async Task FinishTestAsync(bool timedOut, bool answerAlreadySaved = false)
    {
        if (_isFinished || _isFinishing || _attemptId is not Guid attemptId)
            return;

        _isFinishing = true;
        _timer.Stop();
        _autoSaveTimer.Stop();
        SetInputEnabled(false);
        try
        {
            if (!answerAlreadySaved && !await SaveCurrentAnswerAsync())
                return;

            var score = await AttemptService.FinishAttemptAsync(attemptId);
            _attemptCompleted = true;
            _isFinished = true;
            _showSolutionButton.Visible = true;
            _showSolutionButton.Enabled = true;
            _saveAnswerButton.Enabled = false;
            _answerTextBox.Enabled = false;
            _nextButton.Text = "В каталог";
            _nextButton.Enabled = true;
            foreach (var button in _navigationButtons)
                button.Enabled = true;

            var message = timedOut
                ? $"Время вышло!\nРезультат: {score} из {_tasks.Count}."
                : $"Тест завершен.\nРезультат: {score} из {_tasks.Count}.";

            MessageBox.Show(
                this,
                message,
                timedOut ? "Время вышло" : "Тест завершен",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось завершить попытку. Сохранённые ответы остались в базе; повторите завершение.",
                "Ошибка завершения",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            _isFinishing = false;
            if (!_isFinished && !IsDisposed)
                SetInputEnabled(true);
        }
    }

    // ТЗ FR-16: каждые 30 секунд автосохраняем ответ, если он изменился.
    private async void AutoSaveTimer_Tick(object? sender, EventArgs e)
    {
        if (_isFinished || _isFinishing || _attemptId is not Guid attemptId)
            return;

        var questionIndex = _currentQuestionIndex;
        var answerValue = _answerTextBox.Text;
        if (string.Equals(answerValue, _answers[questionIndex], StringComparison.Ordinal))
            return;

        try
        {
            _answers[questionIndex] = answerValue;
            await AttemptService.SaveAnswerAsync(attemptId, _tasks[questionIndex].Id, answerValue);
            if (!IsDisposed)
                _saveStatusLabel.Text = $"Автосохранено в {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            if (!IsDisposed)
                _saveStatusLabel.Text = "Автосохранение не удалось";
        }
    }

    private void SetInputEnabled(bool enabled)
    {
        _answerTextBox.Enabled = enabled;
        _nextButton.Enabled = enabled;
        _saveAnswerButton.Enabled = enabled;
        foreach (var button in _navigationButtons)
            button.Enabled = enabled;
    }

    private string FormatRemainingTime()
    {
        var minutes = _remainingSeconds / 60;
        var seconds = _remainingSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }
}
