namespace VPR
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            panelLeftBorder = new Panel();
            panelRightBorder = new Panel();
            panelMain = new Panel();
            panelAuth = new Panel();
            btnNext = new Button();
            tbAnswer = new TextBox();
            rtbQuestion = new RichTextBox();
            tbPassword = new TextBox();
            labelPassword = new Label();
            tbLogin = new TextBox();
            labelLogin = new Label();
            btNext = new Button();
            panelTop = new Panel();
            labelTimer = new Label();
            labelAuthTitle = new Label();
            labelAuthYear = new Label();
            panelMain.SuspendLayout();
            panelAuth.SuspendLayout();
            panelTop.SuspendLayout();
            SuspendLayout();
            // 
            // panelLeftBorder
            // 
            panelLeftBorder.Dock = DockStyle.Left;
            panelLeftBorder.Location = new Point(0, 0);
            panelLeftBorder.Margin = new Padding(4);
            panelLeftBorder.Name = "panelLeftBorder";
            panelLeftBorder.Size = new Size(35, 1475);
            panelLeftBorder.TabIndex = 0;
            // 
            // panelRightBorder
            // 
            panelRightBorder.Dock = DockStyle.Right;
            panelRightBorder.Location = new Point(2849, 0);
            panelRightBorder.Margin = new Padding(4);
            panelRightBorder.Name = "panelRightBorder";
            panelRightBorder.Size = new Size(35, 1475);
            panelRightBorder.TabIndex = 1;
            // 
            // panelMain
            // 
            panelMain.Controls.Add(panelAuth);
            panelMain.Controls.Add(btNext);
            panelMain.Controls.Add(panelTop);
            panelMain.Dock = DockStyle.Fill;
            panelMain.Location = new Point(35, 0);
            panelMain.Margin = new Padding(4);
            panelMain.Name = "panelMain";
            panelMain.Size = new Size(2814, 1475);
            panelMain.TabIndex = 2;
            // 
            // panelAuth
            // 
            panelAuth.BackColor = Color.White;
            panelAuth.Controls.Add(btnNext);
            panelAuth.Controls.Add(tbAnswer);
            panelAuth.Controls.Add(rtbQuestion);
            panelAuth.Controls.Add(tbPassword);
            panelAuth.Controls.Add(labelPassword);
            panelAuth.Controls.Add(tbLogin);
            panelAuth.Controls.Add(labelLogin);
            panelAuth.Dock = DockStyle.Fill;
            panelAuth.Location = new Point(0, 222);
            panelAuth.Margin = new Padding(4);
            panelAuth.Name = "panelAuth";
            panelAuth.Size = new Size(2814, 1253);
            panelAuth.TabIndex = 5;
            // 
            // btnNext
            // 
            btnNext.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnNext.Location = new Point(2558, 1150);
            btnNext.Margin = new Padding(4);
            btnNext.Name = "btnNext";
            btnNext.Size = new Size(208, 65);
            btnNext.TabIndex = 9;
            btnNext.Text = "Далее";
            btnNext.UseVisualStyleBackColor = true;
            btnNext.Click += btnNext_Click;
            // 
            // tbAnswer
            // 
            tbAnswer.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            tbAnswer.Font = new Font("Segoe UI", 14F);
            tbAnswer.Location = new Point(820, 437);
            tbAnswer.Margin = new Padding(4);
            tbAnswer.Name = "tbAnswer";
            tbAnswer.Size = new Size(1249, 57);
            tbAnswer.TabIndex = 8;
            tbAnswer.TextChanged += tbAnswer_TextChanged_1;
            // 
            // rtbQuestion
            // 
            rtbQuestion.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            rtbQuestion.BorderStyle = BorderStyle.None;
            rtbQuestion.Location = new Point(352, 191);
            rtbQuestion.Margin = new Padding(4);
            rtbQuestion.Name = "rtbQuestion";
            rtbQuestion.Size = new Size(2143, 174);
            rtbQuestion.TabIndex = 7;
            rtbQuestion.Text = "";
            rtbQuestion.TextChanged += rtbQuestion_TextChanged;
            // 
            // tbPassword
            // 
            tbPassword.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            tbPassword.BackColor = SystemColors.Window;
            tbPassword.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);
            tbPassword.Location = new Point(1369, 647);
            tbPassword.Margin = new Padding(4);
            tbPassword.Name = "tbPassword";
            tbPassword.Size = new Size(275, 50);
            tbPassword.TabIndex = 5;
            // 
            // labelPassword
            // 
            labelPassword.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            labelPassword.AutoSize = true;
            labelPassword.BackColor = Color.Transparent;
            labelPassword.Font = new Font("Segoe UI", 10F);
            labelPassword.ForeColor = Color.Gray;
            labelPassword.Location = new Point(1180, 660);
            labelPassword.Margin = new Padding(4, 0, 4, 0);
            labelPassword.Name = "labelPassword";
            labelPassword.Size = new Size(117, 37);
            labelPassword.TabIndex = 4;
            labelPassword.Text = "Пароль ";
            labelPassword.Click += label2_Click;
            // 
            // tbLogin
            // 
            tbLogin.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            tbLogin.Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);
            tbLogin.Location = new Point(1369, 509);
            tbLogin.Margin = new Padding(4);
            tbLogin.Name = "tbLogin";
            tbLogin.Size = new Size(275, 50);
            tbLogin.TabIndex = 3;
            tbLogin.TextChanged += tbUserFio_TextChanged;
            // 
            // labelLogin
            // 
            labelLogin.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            labelLogin.AutoSize = true;
            labelLogin.Font = new Font("Segoe UI", 10.125F, FontStyle.Regular, GraphicsUnit.Point, 204);
            labelLogin.ForeColor = Color.Gray;
            labelLogin.Location = new Point(1180, 522);
            labelLogin.Margin = new Padding(4, 0, 4, 0);
            labelLogin.Name = "labelLogin";
            labelLogin.Size = new Size(93, 37);
            labelLogin.TabIndex = 2;
            labelLogin.Text = "Логин";
            // 
            // btNext
            // 
            btNext.Location = new Point(822, 564);
            btNext.Margin = new Padding(4);
            btNext.Name = "btNext";
            btNext.Size = new Size(208, 65);
            btNext.TabIndex = 4;
            btNext.Text = " Далее ->";
            btNext.UseVisualStyleBackColor = true;
            btNext.Click += btnNext_Click;
            // 
            // panelTop
            // 
            panelTop.Controls.Add(labelTimer);
            panelTop.Controls.Add(labelAuthTitle);
            panelTop.Controls.Add(labelAuthYear);
            panelTop.Dock = DockStyle.Top;
            panelTop.Location = new Point(0, 0);
            panelTop.Margin = new Padding(4);
            panelTop.Name = "panelTop";
            panelTop.Size = new Size(2814, 222);
            panelTop.TabIndex = 0;
            // 
            // labelTimer
            // 
            labelTimer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            labelTimer.AutoSize = true;
            labelTimer.Font = new Font("Segoe UI", 13.875F, FontStyle.Regular, GraphicsUnit.Point, 204);
            labelTimer.Location = new Point(2679, 13);
            labelTimer.Margin = new Padding(4, 0, 4, 0);
            labelTimer.Name = "labelTimer";
            labelTimer.Size = new Size(110, 50);
            labelTimer.TabIndex = 1;
            labelTimer.Text = "45:00";
            // 
            // labelAuthTitle
            // 
            labelAuthTitle.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            labelAuthTitle.AutoSize = true;
            labelAuthTitle.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            labelAuthTitle.ForeColor = Color.MidnightBlue;
            labelAuthTitle.Location = new Point(771, 38);
            labelAuthTitle.Margin = new Padding(4, 0, 4, 0);
            labelAuthTitle.Name = "labelAuthTitle";
            labelAuthTitle.Size = new Size(1013, 72);
            labelAuthTitle.TabIndex = 0;
            labelAuthTitle.Text = "Всероссийские проверочные работы";
            labelAuthTitle.Click += labelAuthTitle_Click;
            // 
            // labelAuthYear
            // 
            labelAuthYear.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
            labelAuthYear.AutoSize = true;
            labelAuthYear.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            labelAuthYear.ForeColor = Color.MidnightBlue;
            labelAuthYear.Location = new Point(1260, 142);
            labelAuthYear.Margin = new Padding(4, 0, 4, 0);
            labelAuthYear.Name = "labelAuthYear";
            labelAuthYear.Size = new Size(244, 59);
            labelAuthYear.TabIndex = 1;
            labelAuthYear.Text = "2026/2027";
            labelAuthYear.Click += labelAuthYear_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(18F, 45F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.ActiveCaption;
            ClientSize = new Size(2884, 1475);
            Controls.Add(panelMain);
            Controls.Add(panelRightBorder);
            Controls.Add(panelLeftBorder);
            Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);
            ForeColor = Color.PaleTurquoise;
            Margin = new Padding(4);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            Shown += Form1_Shown;
            panelMain.ResumeLayout(false);
            panelAuth.ResumeLayout(false);
            panelAuth.PerformLayout();
            panelTop.ResumeLayout(false);
            panelTop.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel panelLeftBorder;
        private Panel panelRightBorder;
        private Panel panelMain;
        private Panel panelTop;
        private Label labelTimer;
        private Button btNext;
        private Panel panelAuth;
        private Label labelAuthTitle;
        private Label labelAuthYear;
        private Label labelLogin;
        private Label labelPassword;
        private TextBox tbLogin;
        private TextBox tbPassword;
        private TextBox tbAnswer;
        private RichTextBox rtbQuestion;
        private Button btnNext;
    }
}
