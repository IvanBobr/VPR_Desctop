using System;
using System.Drawing;
using System.Windows.Forms;

namespace Vpr.Desktop
{
    public static class MaiTheme
    {
        public static readonly Color MaiTurquoise = Color.FromArgb(0, 140, 163);
        public static readonly Color MaiDarkText = Color.FromArgb(45, 52, 54);
        public static readonly Color MaiLightGray = Color.FromArgb(245, 246, 248);

        // 1. Авто-стилизатор для экранов Маши (CabinetControl, VariantBuilderControl, AdminControl)
        public static void ApplyMaiStyle(Control container)
        {
            foreach (Control c in container.Controls)
            {
                if (c is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
                    btn.Height = Math.Max(btn.Height, 42); // Стандарт доступности по высоте клика

                    // Если кнопка не второстепенная (серая/белая) — красим в фирменный бирюзовый
                    if (btn.BackColor != MaiLightGray && btn.BackColor != Color.White)
                    {
                        btn.BackColor = MaiTurquoise;
                        btn.ForeColor = Color.White;
                        btn.FlatAppearance.BorderSize = 0;
                    }
                    else
                    {
                        btn.ForeColor = MaiDarkText;
                        btn.FlatAppearance.BorderColor = MaiTurquoise;
                        btn.FlatAppearance.BorderSize = 1;
                    }
                }
                else if (c is Label lbl)
                {
                    lbl.ForeColor = MaiDarkText;
                    if (lbl.Font.Size >= 14)
                        lbl.Font = new Font("Segoe UI", lbl.Font.Size, FontStyle.Bold);
                }
                else if (c is DataGridView dgv)
                {
                    dgv.BackgroundColor = Color.White;
                    dgv.BorderStyle = BorderStyle.FixedSingle;
                    dgv.EnableHeadersVisualStyles = false;
                    dgv.ColumnHeadersDefaultCellStyle.BackColor = MaiTurquoise;
                    dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                    dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold);
                    dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F);
                    dgv.DefaultCellStyle.ForeColor = MaiDarkText;
                }

                // Рекурсивно проходим по всем вложенным панелям и вкладкам
                if (c.HasChildren)
                {
                    ApplyMaiStyle(c);
                }
            }
        }

        // 2. Лоадер «Загрузка данных...» (для CatalogControl и CabinetControl)
        public static void SetLoadingState(Control parent, bool isLoading, string message = "Загрузка данных...")
        {
            Control[] existing = parent.Controls.Find("pnlMaiLoader", false);

            if (!isLoading)
            {
                foreach (Control c in existing)
                {
                    parent.Controls.Remove(c);
                    c.Dispose();
                }
                return;
            }

            if (existing.Length > 0) return;

            Panel pnlLoader = new Panel
            {
                Name = "pnlMaiLoader",
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            Label lblText = new Label
            {
                Text = message,
                Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold),
                ForeColor = MaiTurquoise,
                AutoSize = true
            };

            ProgressBar pbSpinner = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 25,
                Size = new Size(280, 18)
            };

            // Автоматическое центрирование при изменении размера окна
            pnlLoader.Resize += (s, e) =>
            {
                lblText.Location = new Point((pnlLoader.Width - lblText.Width) / 2, pnlLoader.Height / 2 - 30);
                pbSpinner.Location = new Point((pnlLoader.Width - pbSpinner.Width) / 2, lblText.Bottom + 15);
            };

            pnlLoader.Controls.Add(lblText);
            pnlLoader.Controls.Add(pbSpinner);
            parent.Controls.Add(pnlLoader);
            pnlLoader.BringToFront();
        }

        // 3. Модальное окно ошибки с красным текстом и кнопкой «Повторить»
        public static bool ShowErrorModal(string errorText)
        {
            Form modal = new Form
            {
                Text = "Ошибка подключения",
                Size = new Size(440, 230),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            Label lblIcon = new Label
            {
                Text = "⚠️",
                Font = new Font("Segoe UI", 24F),
                Location = new Point(25, 25),
                AutoSize = true
            };

            Label lblError = new Label
            {
                Text = errorText,
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(214, 48, 49), // Красный цвет ошибки
                Location = new Point(85, 30),
                Size = new Size(320, 80)
            };

            Button btnRetry = new Button
            {
                Text = "🔄 Повторить",
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                BackColor = MaiTurquoise,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(150, 42),
                Location = new Point(105, 130),
                DialogResult = DialogResult.Retry
            };
            btnRetry.FlatAppearance.BorderSize = 0;

            Button btnCancel = new Button
            {
                Text = "Отмена",
                Font = new Font("Segoe UI", 10.5F),
                BackColor = MaiLightGray,
                ForeColor = MaiDarkText,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(120, 42),
                Location = new Point(270, 130),
                DialogResult = DialogResult.Cancel
            };

            modal.Controls.AddRange(new Control[] { lblIcon, lblError, btnRetry, btnCancel });
            modal.AcceptButton = btnRetry;
            modal.CancelButton = btnCancel;

            return modal.ShowDialog() == DialogResult.Retry;
        }
    }
}
