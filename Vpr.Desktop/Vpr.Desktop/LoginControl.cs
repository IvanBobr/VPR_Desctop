namespace Vpr.Desktop;

public sealed class LoginControl : UserControl
{
    private readonly MainForm _host;
    private readonly TextBox _loginTextBox;
    private readonly TextBox _passwordTextBox;

    public LoginControl(MainForm host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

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

        var loginButton = new Button
        {
            Text = "Войти",
            AutoSize = true,
            Anchor = AnchorStyles.None
        };
        loginButton.Click += LoginButton_Click;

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
        layout.Controls.Add(loginButton, 0, 3);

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
    }

    private void LoginButton_Click(object? sender, EventArgs e)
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

        _host.ShowScreen(new CatalogControl(_host.Repository));
    }
}
