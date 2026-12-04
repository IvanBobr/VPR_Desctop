using System.Diagnostics;
using Vpr.Core.Interfaces;

namespace Vpr.Desktop;

public sealed class LoginControl : UserControl
{
    private readonly MainForm _host;
    private readonly IUserService _userService;
    private readonly TextBox _loginTextBox;
    private readonly TextBox _passwordTextBox;
    private readonly Button _loginButton;

    public LoginControl(MainForm host, IUserService userService)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));

        var title = new Label
        {
            Text = "Вход в систему",
            AutoSize = true,
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            Anchor = AnchorStyles.None
        };

        _loginTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Логин",
            AccessibleName = "Логин"
        };

        _passwordTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Пароль",
            AccessibleName = "Пароль",
            UseSystemPasswordChar = true
        };

        _loginButton = new Button
        {
            Text = "Войти",
            AutoSize = true,
            Anchor = AnchorStyles.None
        };
        _loginButton.Click += LoginButton_Click;

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(16),
            Anchor = AnchorStyles.None
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(_loginTextBox, 0, 1);
        layout.Controls.Add(_passwordTextBox, 0, 2);
        layout.Controls.Add(_loginButton, 0, 3);

        var container = new Panel { Dock = DockStyle.Fill };
        container.Controls.Add(layout);
        layout.Location = new Point(
            (container.ClientSize.Width - layout.Width) / 2,
            (container.ClientSize.Height - layout.Height) / 2);
        container.Resize += (_, _) =>
        {
            layout.Location = new Point(
                (container.ClientSize.Width - layout.Width) / 2,
                (container.ClientSize.Height - layout.Height) / 2);
        };

        Controls.Add(container);
        // Применяем фирменный стиль МАИ к экрану входа
        this.BackColor = Color.White;
        container.BackColor = Color.White;
        title.ForeColor = MaiTheme.MaiDarkText;
        _loginTextBox.Font = new Font("Segoe UI", 11F);
        _passwordTextBox.Font = new Font("Segoe UI", 11F);
        _loginButton.MinimumSize = new Size(320, 42);
        MaiTheme.ApplyMaiStyle(this);

    }

    private async void LoginButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_loginTextBox.Text) ||
            string.IsNullOrWhiteSpace(_passwordTextBox.Text))
        {
            MessageBox.Show(
                this,
                "Введите логин и пароль.",
                "Ошибка входа",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _loginButton.Enabled = false;
        try
        {
            var userId = await _userService.AuthenticateAsync(
                _loginTextBox.Text.Trim(),
                _passwordTextBox.Text);

            if (userId is null)
            {
                MessageBox.Show(
                    this,
                    "Неверный логин или пароль.",
                    "Ошибка входа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var role = await _userService.GetUserRoleAsync(userId.Id);
            _host.SetAuthenticatedUser(userId.Id, role);
            _host.ShowScreen(new CatalogControl(
                _host,
                _host.Repository));
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            MessageBox.Show(
                this,
                "Не удалось выполнить вход. Проверьте подключение к локальной базе данных.",
                "Ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed)
                _loginButton.Enabled = true;
        }
    }
}