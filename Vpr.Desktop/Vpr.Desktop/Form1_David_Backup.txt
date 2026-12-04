using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;

namespace VPR
{
    public partial class Form1 : Form
    {
        // --- НАШИ ПЕРЕМЕННЫЕ ---
        private int timeLeft = 2700;                                   // Время на тест (45 минут)
        private System.Windows.Forms.Timer quizTimer = new System.Windows.Forms.Timer(); // Переменная таймера
        private List<VprQuestion> questions = new List<VprQuestion>(); // Список всех вопросов
        private int currentQuestionIndex = 0;                          // Номер текущего вопроса
                                                                       // -----------------------
                                                                       // Наш собственный массив для хранения ответов ученика (максимум на 100 вопросов)
        private string[] savedAnswers = new string[100];
        // Структура для хранения данных теста в каталоге
        public class VprCatalogItem { public int Id; public string Title; public int Grade; }
        private List<VprCatalogItem> catalogTests = new List<VprCatalogItem>();

        // Список реальных попыток ученика за текущую сессию
        private List<string[]> realAttempts = new List<string[]>();
        private string currentTestTitle = "ВПР Математика";
        private string currentTestGrade = "4 класс";


        public Form1()
        {
            // Инициализация компонентов формы
            InitializeComponent();
        }

        // Событие, которое срабатывает при загрузке приложения
        private void Form1_Load(object sender, EventArgs e)
        {
            CustomizeMaiStyle();
            LoadHistoryFromFile();


            // Настраиваем таймер, но НЕ запускаем его здесь!
            quizTimer.Interval = 1000;
            quizTimer.Tick += quizTimer_Tick;

            // Сразу пишем статичное время в шапку при запуске приложения
            Control[] timers = Controls.Find("labelTimer", true);
            if (timers.Length > 0 && timers[0] is Label lblTimer)
            {
                lblTimer.Text = "45:00";
            }
            //ShowCatalogScreen();
        }

        private void Form1_Shown(object sender, EventArgs e)
        {
            // Загружаем задачи в память
            LoadQuestions();

            // Скрываем элементы теста при запуске, чтобы они не накладывались на логин
            Control[] rtbs = Controls.Find("rtbQuestion", true);
            if (rtbs.Length > 0) rtbs[0].Visible = false;

            Control[] tbs = Controls.Find("tbAnswer", true);
            if (tbs.Length > 0) tbs[0].Visible = false;
        }

        // Наш метод для покраски элементов в стиль ВПР / МАИ
        private void CustomizeMaiStyle()
        {
            Color maiTurquoise = Color.FromArgb(0, 140, 163);
            Color maiDarkText = Color.FromArgb(45, 52, 54);
            Color maiLightBg = Color.FromArgb(244, 246, 249);

            this.BackColor = maiLightBg;
            this.Text = "Симулятор ВПР — Математика";
            this.Font = new Font("Segoe UI", 11F, FontStyle.Regular);

            // 1. Покраска боковых рамок
            Control[] leftBorders = Controls.Find("panelLeftBorder", true);
            if (leftBorders.Length > 0) leftBorders[0].BackColor = maiTurquoise;

            Control[] rightBorders = Controls.Find("panelRightBorder", true);
            if (rightBorders.Length > 0) rightBorders[0].BackColor = maiTurquoise;

            // 2. Настройка таймера
            Control[] timers = Controls.Find("labelTimer", true);
            if (timers.Length > 0)
            {
                timers[0].ForeColor = maiDarkText;
                timers[0].Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            }

            // 3. Стиль кнопки "Далее"
            Control[] nextButtons = Controls.Find("btnNext", true);
            if (nextButtons.Length > 0 && nextButtons[0] is Button btnNext)
            {
                btnNext.FlatStyle = FlatStyle.Flat;
                btnNext.BackColor = maiTurquoise;
                btnNext.ForeColor = Color.White;
                btnNext.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
                btnNext.FlatAppearance.BorderSize = 0;
                btnNext.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 168, 196);
                btnNext.Cursor = Cursors.Hand;
                btnNext.BringToFront();
            }

            // 4. СИНЙ БАННЕР СЛЕВА (Оформление заголовка)
            // 4. СИНЙ БАННЕР СЛЕВА (Идеальное выравнивание и один цвет шрифта)
            Panel leftBanner = new Panel();
            leftBanner.Dock = DockStyle.Left;
            leftBanner.Width = (int)(this.ClientSize.Width * 0.38);
            leftBanner.BackColor = maiTurquoise;
            this.Controls.Add(leftBanner);
            leftBanner.SendToBack();

            // Единый красивый цвет для всего текста на баннере
            Color bannerTextColor = Color.FromArgb(220, 245, 250);

            // 4.1. Главная крупная аббревиатура
            Label lblVpr = new Label();
            lblVpr.Text = "ВПР";
            lblVpr.Font = new Font("Segoe UI", 36F, FontStyle.Bold);
            lblVpr.ForeColor = bannerTextColor; // Изменили с белого на нежно-бирюзовый
            lblVpr.AutoSize = true;
            lblVpr.Location = new Point(33, this.ClientSize.Width > 0 ? this.ClientSize.Height / 3 - 60 : 100);
            leftBanner.Controls.Add(lblVpr);

            // 4.2. Предмет и класс
            Label lblSubject = new Label();
            lblSubject.Text = "по математике";
            lblSubject.Font = new Font("Segoe UI Semibold", 20F, FontStyle.Bold);
            lblSubject.ForeColor = bannerTextColor;
            lblSubject.AutoSize = true;
            lblSubject.Location = new Point(40, lblVpr.Bottom + 10); // Ровно по линии X = 40
            leftBanner.Controls.Add(lblSubject);

            // 4.3. Небольшая подпись снизу
            Label lblSub = new Label();
            lblSub.Text = "Симулятор разработан командой 'Выжившие после релиза' при поддержке МАИ .\nПроверьте свои знания перед реальным экзаменом.";
            lblSub.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            lblSub.ForeColor = bannerTextColor; // Изменили с белого на нежно-бирюзовый
            lblSub.AutoSize = false;
            lblSub.Width = leftBanner.Width - 60;
            lblSub.Height = 100;
            lblSub.Location = new Point(40, lblSubject.Bottom + 30); // Ровно по линии X = 40
            leftBanner.Controls.Add(lblSub);


            // 4.4. ОФИЦИАЛЬНЫЙ КОПИРАЙТ В САМЫЙ НИЗ БАННЕРА
            Label lblYear = new Label();
            lblYear.Text = "© 1997—2026 МАИ"; // Добавили красивый диапазон годов
            lblYear.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold); // Сделали шрифт чуть аккуратнее
            lblYear.ForeColor = Color.FromArgb(195, 235, 245); // Приятный светлый оттенок на синем фоне
            lblYear.AutoSize = true;

            // Позиционируем в самый низ левого баннера с аккуратными отступами
            lblYear.Location = new Point(40, this.ClientSize.Height - 55);
            lblYear.Anchor = AnchorStyles.Left | AnchorStyles.Bottom; // Фиксируем в углу
            leftBanner.Controls.Add(lblYear);


            // 5. ВЫРАВНИВАНИЕ ВЕРХНЕГО ЗАГОЛОВКА
            int whiteZoneWidth = this.ClientSize.Width - leftBanner.Width;
            int whiteZoneLeft = leftBanner.Width;

            foreach (Control ctrl in this.Controls)
            {
                if (ctrl is Label && (ctrl.Text.Contains("Всероссийские") || ctrl.Text.Contains("2026")))
                {
                    ctrl.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
                    ctrl.ForeColor = Color.FromArgb(30, 39, 46);
                    ctrl.Left = whiteZoneLeft + (whiteZoneWidth - ctrl.Width) / 2;
                }
            }

            // 6. КАРТОЧКА ДЛЯ ИНСТРУКЦИЙ
            Panel panelInfoCard = new Panel();
            panelInfoCard.Name = "dynamicInfoCard";
            panelInfoCard.BackColor = Color.White;
            panelInfoCard.Size = new Size(whiteZoneWidth - 100, 220);
            panelInfoCard.Location = new Point(whiteZoneLeft + 50, this.ClientSize.Height / 4 + 20);
            this.Controls.Add(panelInfoCard);
            panelInfoCard.BringToFront();

            Label lblInfoTitle = new Label();
            lblInfoTitle.Text = "ИНСТРУКЦИЯ ПО ВЫПОЛНЕНИЮ РАБОТЫ";
            lblInfoTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblInfoTitle.ForeColor = maiTurquoise;
            lblInfoTitle.AutoSize = true;
            lblInfoTitle.Location = new Point(25, 20);
            panelInfoCard.Controls.Add(lblInfoTitle);

            Label lblInfoText = new Label();
            lblInfoText.Text = "• На выполнение работы по математике даётся 45 минут.\n" +
                              "• Работа включает в себя 5 заданий базового уровня.\n" +
                              "• При выполнении заданий калькулятором пользоваться нельзя.\n" +
                              "• Начните работу с ввода выданных вам логина и пароля.";
            lblInfoText.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            lblInfoText.ForeColor = Color.FromArgb(112, 128, 144);
            lblInfoText.Size = new Size(panelInfoCard.Width - 50, 130);
            lblInfoText.Location = new Point(25, 55);
            panelInfoCard.Controls.Add(lblInfoText);


            // 7. НАСТРОЙКА И ВЫРАВНИВАНИЕ ПОЛЕЙ ВВОДА СТОЛБИКОМ
            // 7. НАСТРОЙКА И ВЫРАВНИВАНИЕ ПОЛЕЙ ВВОДА СТОЛБИКОМ
            int startX = whiteZoneLeft + 75;
            int startY = panelInfoCard.Bottom + 35;

            Control[] logins = Controls.Find("tbLogin", true);
            if (logins.Length > 0 && logins[0] is TextBox tbLogin)
            {
                if (tbLogin.Parent != this)
                {
                    tbLogin.Parent.Controls.Remove(tbLogin);
                    this.Controls.Add(tbLogin);
                }

                tbLogin.BorderStyle = BorderStyle.FixedSingle;
                tbLogin.Font = new Font("Segoe UI", 13F);
                tbLogin.Width = 320;
                tbLogin.Location = new Point(startX + 90, startY);
                tbLogin.Visible = true;
                tbLogin.BringToFront();

                Label dynamicLabelLogin = new Label();
                dynamicLabelLogin.Name = "dynLabelLogin";
                dynamicLabelLogin.Text = "Логин";
                dynamicLabelLogin.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
                dynamicLabelLogin.ForeColor = maiDarkText;
                dynamicLabelLogin.AutoSize = true;
                dynamicLabelLogin.Location = new Point(startX, startY + 3);
                this.Controls.Add(dynamicLabelLogin);
                dynamicLabelLogin.BringToFront();
            }

            Control[] passwords = Controls.Find("tbPassword", true);
            if (passwords.Length > 0 && passwords[0] is TextBox tbPassword)
            {
                if (tbPassword.Parent != this)
                {
                    tbPassword.Parent.Controls.Remove(tbPassword);
                    this.Controls.Add(tbPassword);
                }

                tbPassword.BorderStyle = BorderStyle.FixedSingle;
                tbPassword.Font = new Font("Segoe UI", 13F);
                tbPassword.Width = 320;
                tbPassword.UseSystemPasswordChar = true;
                tbPassword.Location = new Point(startX + 90, startY + 60);
                tbPassword.Visible = true;
                tbPassword.BringToFront();

                Label dynamicLabelPassword = new Label();
                dynamicLabelPassword.Name = "dynLabelPassword";
                dynamicLabelPassword.Text = "Пароль";
                dynamicLabelPassword.Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold);
                dynamicLabelPassword.ForeColor = maiDarkText;
                dynamicLabelPassword.AutoSize = true;
                dynamicLabelPassword.Location = new Point(startX, startY + 63);
                this.Controls.Add(dynamicLabelPassword);
                dynamicLabelPassword.BringToFront();
            }

            Control[] oldLabelLogins = Controls.Find("labelLogin", true);
            if (oldLabelLogins.Length > 0) oldLabelLogins[0].Visible = false;

            Control[] oldLabelPasswords = Controls.Find("labelPassword", true);
            if (oldLabelPasswords.Length > 0) oldLabelPasswords[0].Visible = false;

            // 8. ДОБАВЛЕНИЕ СИМВОЛИКИ МАИ БЕЗ СЕРОЙ РАМОЧКИ
            PictureBox pbMaiWatermark = new PictureBox();
            pbMaiWatermark.Name = "dynamicMaiWatermark";
            pbMaiWatermark.Size = new Size(110, 100);
            pbMaiWatermark.SizeMode = PictureBoxSizeMode.Zoom;
            pbMaiWatermark.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;

            // РЕШЕНИЕ ПРОБЛЕМЫ: Задаем фону логотипа ТОЧНЫЙ бирюзовый цвет вашей нижней рамки/кнопки
            pbMaiWatermark.BackColor = Color.White; // Фирменный бирюзовый МАИ

            // Вычисляем координаты (сдвиг влево от правого края, чтобы не накладываться на кнопку)
            int logoX = this.ClientSize.Width - 1050;
            int logoY = this.ClientSize.Height - pbMaiWatermark.Height - 35;
            pbMaiWatermark.Location = new Point(logoX, logoY);

            // Загружаем логотип
            string watermarkPath = "logo_mai.png";
            if (System.IO.File.Exists(watermarkPath))
            {
                pbMaiWatermark.Image = Image.FromFile(watermarkPath);
            }

            this.Controls.Add(pbMaiWatermark);
            pbMaiWatermark.BringToFront();





        }



        // Заполняем тест реальными задачами ВПР по математике
        private void LoadQuestions()
        {
            questions.Clear();

            questions.Add(new VprQuestion(
                "Задание 1.\n\nВычислите значение выражения:\n720 / 8 + 14 * 6 - 25.",
                "149"));

            questions.Add(new VprQuestion(
                "Задание 2.\n\nПередача «Умники и умницы» началась в 12 часов 15 минут и продолжалась 45 минут. В каком часу закончилась передача? (Ответ запишите в формате ЧЧ:ММ, например, 13:00).",
                "13:00"));

            questions.Add(new VprQuestion(
                "Задание 3.\n\nВ коробке лежат карандаши: 6 красных, 5 синих и 4 зеленых. Какое наименьшее количество карандашей нужно достать из коробки не глядя, чтобы среди них обязательно оказался хотя бы один зеленый карандаш?",
                "12"));

            questions.Add(new VprQuestion(
                "Задание 4.\n\nДля ремонта школы купили 8 банок белой краски по цене 450 рублей за банку и 5 банок синей краски. За всю покупку заплатили 6100 рублей. Сколько рублей стоит одна банка синей краски?",
                "500"));

            questions.Add(new VprQuestion(
                "Задание 5.\n\nЛист бумаги квадратной формы со стороной 8 см разрезали на два равных прямоугольника. Найдите периметр одного из получившихся прямоугольников (в сантиметрах). В ответ запишите только число.",
                "24"));
        }

        // Метод вывода текущего вопроса на экран
        // Метод вывода текущего вопроса на экран (Буквы больше не обрезаются)
        // Исправленный метод: текст больше никогда не залезет за границы
        private void ShowCurrentQuestion()
        {

            if (currentQuestionIndex < questions.Count)
            {
                Color maiTurquoise = Color.FromArgb(0, 140, 163);
                Color maiDarkText = Color.FromArgb(45, 52, 54);
                Color maiLightGray = Color.FromArgb(240, 243, 245);

                int bannerWidth = (int)(this.ClientSize.Width * 0.38);
                int whiteZoneWidth = this.ClientSize.Width - bannerWidth;

                // ГЕОМЕТРИЯ ЦЕНТРАЛЬНОЙ ЗОНЫ (Для задачи и ответа)
                int taskTopY = 300;
                int taskHeight = 300;
                int labelY = 650;
                int textBoxY = labelY + 60;

                // =============================================================
                // 1. ВЕРТИКАЛЬНЫЙ СЧЁТЧИК ЗАДАНИЙ (СПРАВА)
                // =============================================================
                Control[] existingPanels = this.Controls.Find("pnlProgressTable", true);
                if (existingPanels.Length > 0) this.Controls.Remove(existingPanels[0]);

                Panel pnlProgressTable = new Panel();
                pnlProgressTable.Name = "pnlProgressTable";
                pnlProgressTable.Size = new Size(65, this.ClientSize.Height - 200);

                int panelX = this.ClientSize.Width - pnlProgressTable.Width - 35;
                pnlProgressTable.Location = new Point(panelX, 195);
                pnlProgressTable.BackColor = Color.Transparent;
                this.Controls.Add(pnlProgressTable);

                int boxWidth = 45;
                int boxHeight = 45;
                int gap = 12;

                for (int i = 0; i < questions.Count; i++)
                {
                    Label lblBox = new Label();
                    lblBox.Text = (i + 1).ToString();
                    lblBox.Size = new Size(boxWidth, boxHeight);
                    lblBox.Location = new Point(10, i * (boxHeight + gap));
                    lblBox.TextAlign = ContentAlignment.MiddleCenter;
                    lblBox.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

                    if (i == currentQuestionIndex)
                    {
                        lblBox.BackColor = maiTurquoise;
                        lblBox.ForeColor = Color.White;
                    }
                    else if (i < currentQuestionIndex)
                    {
                        lblBox.BackColor = Color.FromArgb(200, 214, 214);
                        lblBox.ForeColor = maiDarkText;
                    }
                    else
                    {
                        lblBox.BackColor = maiLightGray;
                        lblBox.ForeColor = Color.Gray;
                    }

                    lblBox.BorderStyle = BorderStyle.FixedSingle;
                    // --- ДОБАВЛЯЕМ КЛИКАБЕЛЬНОСТЬ КУБИКАМ ---
                    // --- ИНТЕРАКТИВНЫЙ КЛИК С СОХРАНЕНИЕМ ОТВЕТА ---
                    // --- ИНТЕРАКТИВНЫЙ КЛИК С НАШИМ МАССИВОМ ---
                    // --- НАДЁЖНЫЙ ИНТЕРАКТИВНЫЙ КЛИК ---
                    // --- ИДЕАЛЬНЫЙ ИЗОЛИРОВАННЫЙ КЛИК ПО КУБИКАМ ---
                    // --- ЧИСТЫЙ КЛИК ПО КУБИКАМ (БЕЗ ЗАТИРАНИЯ ПАМЯТИ) ---
                    lblBox.Cursor = Cursors.Hand;
                    int questionIndexForClick = i;
                    lblBox.Click += (s, e) => {
                        // Сначала принудительно сохраняем то, что сейчас введено на экране, в текущий индекс
                        Control[] answerBox = this.Controls.Find("tbAnswer", true);
                        if (answerBox.Length > 0 && answerBox[0] is TextBox tbCurrent)
                        {
                            savedAnswers[currentQuestionIndex] = tbCurrent.Text;
                        }

                        // Переключаем индекс задания на кубик, по которому кликнули
                        currentQuestionIndex = questionIndexForClick;

                        // Мгновенно перерисовываем экран
                        ShowCurrentQuestion();
                    };






                    // ----------------------------------------

                    pnlProgressTable.Controls.Add(lblBox);
                }

                pnlProgressTable.BringToFront();

                // =============================================================
                // 2. НАСТРОЙКА БЛОКА ЗАДАНИЯ (С ИНДЕКСОМ)
                // =============================================================
                Control[] rtbs = Controls.Find("rtbQuestion", true);
                if (rtbs.Length > 0 && rtbs[0] is RichTextBox rtb)
                {
                    rtb.Visible = true;

                    // ====================================================================
                    // РЕШЕНИЕ ПРОБЛЕМЫ: Вырываем RichTextBox на главную форму, если он застрял в панели каталога
                    // ====================================================================
                    if (rtb.Parent != this && rtb.Parent?.Name != "pnlTaskCard")
                    {
                        if (rtb.Parent != null) rtb.Parent.Controls.Remove(rtb);
                        this.Controls.Add(rtb);
                    }
                    // ====================================================================

                    // Сновы создаем фоновую панель-карточку для самого условия (чтобы было красиво как на веб-панели)
                    Control[] existingCards = this.Controls.Find("pnlTaskCard", true);
                    if (existingCards.Length > 0) this.Controls.Remove(existingCards[0]);

                    int usableWhiteWidth = whiteZoneWidth - pnlProgressTable.Width - 100;

                    Panel pnlTaskCard = new Panel();
                    pnlTaskCard.Name = "pnlTaskCard";
                    pnlTaskCard.Location = new Point(bannerWidth + 40, taskTopY);
                    pnlTaskCard.Size = new Size(usableWhiteWidth, taskHeight);

                    // Фирменный стиль веб-карточки
                    pnlTaskCard.BackColor = Color.FromArgb(245, 246, 248);
                    pnlTaskCard.BorderStyle = BorderStyle.FixedSingle;

                    this.Controls.Add(pnlTaskCard);

                    // Переносим RichTextBox ЖЕСТКО внутрь этой новой карточки
                    if (rtb.Parent != pnlTaskCard)
                    {
                        if (rtb.Parent != null) rtb.Parent.Controls.Remove(rtb);
                        pnlTaskCard.Controls.Add(rtb);
                    }

                    rtb.Dock = DockStyle.None;
                    rtb.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

                    // Внутренние отступы, чтобы пример смотрелся просторно
                    rtb.Location = new Point(15, 15);
                    rtb.Size = new Size(pnlTaskCard.Width - 30, pnlTaskCard.Height - 30);

                    rtb.BackColor = Color.FromArgb(245, 246, 248);
                    rtb.BorderStyle = BorderStyle.None;
                    rtb.ScrollBars = RichTextBoxScrollBars.None;
                    rtb.RightMargin = 0;
                    rtb.WordWrap = true;

                    // НАПОЛНЯЕМ ТЕКСТОМ (Теперь он железно появится!)
                    rtb.Text = questions[currentQuestionIndex].QuestionText;

                    rtb.SelectAll();
                    rtb.SelectionFont = new Font("Segoe UI Semibold", 15F, FontStyle.Bold);
                    rtb.SelectionColor = maiDarkText;
                    rtb.SelectionAlignment = HorizontalAlignment.Left;
                    rtb.SelectionIndent = 10;
                    rtb.SelectionRightIndent = 10;
                    rtb.DeselectAll();

                    // Выводим всю карточку с примером на самый передний план
                    pnlTaskCard.BringToFront();
                }




                // =============================================================
                // 3. НАСТРОЙКА БЛОКА ОТВЕТА (С ИНДЕКСОМ)
                // =============================================================
                Control[] tbs = Controls.Find("tbAnswer", true);
                if (tbs.Length > 0 && tbs[0] is TextBox tb) // Добавили индекс [0]
                {
                    if (tb.Parent != this)
                    {
                        tb.Parent.Controls.Remove(tb);
                        this.Controls.Add(tb);
                    }

                    tb.Visible = true;
                    tb.BorderStyle = BorderStyle.FixedSingle;
                    tb.Font = new Font("Segoe UI", 16F);
                    tb.Width = 260;
                    // --- СТРАХОВКА: СОХРАНЕНИЕ ПРИ УХОДЕ КУРСОРA ИЗ ПОЛЯ ---
                    tb.Leave -= (s, ev) => { };
                    tb.Leave += (s, ev) => {
                        if (s is TextBox tbLeave)
                        {
                            savedAnswers[currentQuestionIndex] = tbLeave.Text;
                        }
                    };

                    // --- ЗАМЕНА СТРОКИ tb.Text = ""; ---
                    // Если в нашем независимом массиве есть сохраненный ответ — показываем его!
                    // Убедитесь, что этот блок написан именно так, и под tb.Width = 260 нет никаких TextChanged!
                    if (!string.IsNullOrEmpty(savedAnswers[currentQuestionIndex]))
                    {
                        tb.Text = savedAnswers[currentQuestionIndex];
                    }
                    else
                    {
                        tb.Text = "";
                    }

                    // ------------------------------------


                    int usableWhiteWidth = whiteZoneWidth - pnlProgressTable.Width - 60;
                    tb.Location = new Point(bannerWidth + (usableWhiteWidth - tb.Width) / 2 + 40, textBoxY);

                    Label lblAnsTitle;
                    Control[] existingLabels = this.Controls.Find("dynamicAnsTitle", true);
                    if (existingLabels.Length > 0 && existingLabels[0] is Label oldLabel) // Добавили индекс [0]
                    {
                        lblAnsTitle = oldLabel;
                    }
                    else
                    {
                        lblAnsTitle = new Label();
                        lblAnsTitle.Name = "dynamicAnsTitle";
                        this.Controls.Add(lblAnsTitle);
                    }

                    lblAnsTitle.Text = "Введите ваш ответ:";
                    lblAnsTitle.Font = new Font("Segoe UI Semibold", 13F, FontStyle.Bold);
                    lblAnsTitle.ForeColor = maiTurquoise;
                    lblAnsTitle.AutoSize = true;
                    lblAnsTitle.Location = new Point(bannerWidth + (usableWhiteWidth - lblAnsTitle.Width) / 2 + 40, labelY);

                    lblAnsTitle.BringToFront();
                    tb.BringToFront();
                    tb.Focus();
                }

                // Кнопка "Далее" (С индексом)
                // Кнопка "Далее" (Сброс привязок дизайнера Ивана и свободное перемещение влево)
                // Кнопка "Далее" (Свободное смещение влево без пропадания)
                Control[] nextButtons = Controls.Find("btnNext", true);
                if (nextButtons.Length > 0 && nextButtons[0] is Button btnNext)
                {
                    // Насильно переносим кнопку на главную форму, если она была внутри панели Ивана
                    if (btnNext.Parent != this)
                    {
                        btnNext.Parent.Controls.Remove(btnNext);
                        this.Controls.Add(btnNext);
                    }

                    // Жестко привязываем к НИЗУ, но отвязываем от ПРАВОГО края!
                    btnNext.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                    btnNext.Dock = DockStyle.None;

                    // Задаем точное расположение: отступ 160 пикселей влево от правого края формы
                    int nextX = this.ClientSize.Width - btnNext.Width - 160;
                    int nextY = this.ClientSize.Height - btnNext.Height - 45;

                    btnNext.Location = new Point(nextX, nextY);

                    // Выбиваем на самый передний план
                    // Выбиваем на самый передний план
                    btnNext.BringToFront();

                    // --- ВСТАВЬТЕ ЭТИ 3 СТРОЧКИ ПРЯМО СЮДА ---
                    btnNext.Visible = true;
                    btnNext.TabStop = true;
                    btnNext.Height = 45;
                    // -----------------------------------------
                }



            }


        }



        private void ShowCatalogScreen()
        {
            Color maiTurquoise = Color.FromArgb(0, 140, 163);
            Color maiDarkText = Color.FromArgb(45, 52, 54);
            Color maiLightGray = Color.FromArgb(245, 246, 248);
            int bannerWidth = (int)(this.ClientSize.Width * 0.38);
            int whiteZoneWidth = this.ClientSize.Width - bannerWidth;

            // ====================================================================
            // АРХИТЕКТУРНЫЙ ФИКС: Находим истинный контейнер, в котором живет проект Ивана
            // ====================================================================
            Control parentContainer = this; // По умолчанию сама форма
            Control[] findRtb = this.Controls.Find("rtbQuestion", true);
            if (findRtb.Length > 0 && findRtb[0].Parent != null)
            {
                parentContainer = findRtb[0].Parent; // Забираем скрытую панель Ивана!
            }

            // Силовая очистка ИМЕННО ЭТОГО контейнера от элементов логина и старого дизайна
            List<Control> toRemove = new List<Control>();
            foreach (Control c in parentContainer.Controls)
            {
                if (c.Name != "lblTimer" && c.Name != "btnNext" && c.Name != "rtbQuestion" && c.Name != "tbAnswer")
                {
                    toRemove.Add(c);
                }
            }
            foreach (Control c in toRemove) parentContainer.Controls.Remove(c);
            // ====================================================================

            if (catalogTests == null || catalogTests.Count == 0)
            {
                catalogTests = new List<VprCatalogItem>();
                catalogTests.Add(new VprCatalogItem { Id = 1, Title = "ВПР Математика. Вариант 1", Grade = 4 });
                catalogTests.Add(new VprCatalogItem { Id = 2, Title = "ВПР Математика. Вариант 2", Grade = 4 });
                catalogTests.Add(new VprCatalogItem { Id = 3, Title = "ВПР Математика. Экзамен", Grade = 5 });
                catalogTests.Add(new VprCatalogItem { Id = 4, Title = "ВПР Математика. Профильный", Grade = 6 });
            }

            // Передаем правильный контейнер в сборщик интерфейса
            BuildActualCatalogLayout(bannerWidth, whiteZoneWidth, maiTurquoise, maiDarkText, maiLightGray, parentContainer);
        }



        private void BuildActualCatalogLayout(int bannerWidth, int whiteZoneWidth, Color maiTurquoise, Color maiDarkText, Color maiLightGray, Control parentContainer)
        {
            // --- ПРЯЧЕМ КНОПКУ "ДАЛЕЕ" В КАТАЛОГЕ (ОНА ТУТ НЕ НУЖНА) ---
            Control[] nextBtns = this.Controls.Find("btnNext", true);
            if (nextBtns.Length > 0) nextBtns[0].Visible = false;
            // ----------------------------------------------------------

            // ... дальше идёт создание заголовка lblHeader и остального каталога ...

            // Главный заголовок
            Label lblHeader = new Label
            {
                Name = "lblCatalogHeader",
                Text = "Каталог проверочных работ по математике",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = maiDarkText,
                Location = new Point(40, 40),
                AutoSize = true
            };
            parentContainer.Controls.Add(lblHeader);

            // Кнопка перехода в Личный Кабинет
            // Кнопка перехода в Личный Кабинет (справа вверху белого поля)
            // Кнопка перехода в Личный Кабинет (автоматически привязывается к родителю заголовка)
            Button btnGoToCabinet = new Button
            {
                Name = "btnGoToCabinet",
                Text = "👤 Личный кабинет",
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = maiTurquoise,
                Size = new Size(230, 42),
                Location = new Point(whiteZoneWidth - 230, 35),
                FlatStyle = FlatStyle.Flat,
                TabIndex = 10
            };
            btnGoToCabinet.FlatAppearance.BorderColor = maiTurquoise;
            btnGoToCabinet.FlatAppearance.BorderSize = 1;
            btnGoToCabinet.Click += (s, ev) => { ShowCabinetScreen(); };

            // Добавляем кнопку строго в тот же контейнер, где лежит заголовок lblHeader
            if (lblHeader.Parent != null)
            {
                lblHeader.Parent.Controls.Add(btnGoToCabinet);
            }
            else
            {
                this.Controls.Add(btnGoToCabinet);
            }



            // Подпись фильтра
            Label lblFilter = new Label
            {
                Name = "lblCatalogFilterTitle",
                Text = "Выберите класс:",
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                ForeColor = maiTurquoise,
                Location = new Point(40, 113),
                AutoSize = true
            };
            parentContainer.Controls.Add(lblFilter);

            // Выпадающий список (Комбобокс)
            ComboBox cbGrade = new ComboBox
            {
                Name = "cbGradeFilter",
                Location = new Point(50, 155),
                Width = 200,
                Font = new Font("Segoe UI", 11F),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Visible = true,
                TabIndex = 0
            };
            cbGrade.Items.AddRange(new string[] { "4 класс", "5 класс", "6 класс" });
            cbGrade.SelectedIndex = -1;
            parentContainer.Controls.Add(cbGrade);

            // Контейнер карточек
            FlowLayoutPanel flpCards = new FlowLayoutPanel
            {
                Name = "flpCatalogCards",
                Location = new Point(40, 220),
                Size = new Size(whiteZoneWidth - 40, this.ClientSize.Height - 250),
                AutoScroll = true,
                BackColor = Color.White
            };
            parentContainer.Controls.Add(flpCards);

            Action<int> RenderCards = (filterGrade) => {
                flpCards.Controls.Clear();
                int currentTabIndex = 2;

                foreach (var test in catalogTests)
                {
                    if (filterGrade != 0 && test.Grade != filterGrade) continue;

                    Panel pnlCard = new Panel
                    {
                        Size = new Size(310, 200),
                        BackColor = Color.FromArgb(235, 245, 247),
                        BorderStyle = BorderStyle.FixedSingle,
                        Margin = new Padding(0, 0, 30, 30)
                    };

                    Label lblTitle = new Label { Text = test.Title, Font = new Font("Segoe UI", 14F, FontStyle.Bold), ForeColor = maiDarkText, Location = new Point(15, 15), Size = new Size(280, 55) };
                    Label lblDesc = new Label { Text = $"Вариант подготовки.\nКласс: {test.Grade}", Font = new Font("Segoe UI", 10.5F), ForeColor = Color.Gray, Location = new Point(15, 80), Size = new Size(280, 45) };

                    Button btnStart = new Button
                    {
                        Text = "Начать тест",
                        Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                        BackColor = maiTurquoise,
                        ForeColor = Color.White,
                        Location = new Point(15, 135),
                        Size = new Size(280, 50),
                        FlatStyle = FlatStyle.Flat,
                        Tag = test.Id,
                        TabIndex = currentTabIndex++
                    };
                    btnStart.FlatAppearance.BorderSize = 0;

                    btnStart.Click += (s, e) => {
                        currentTestTitle = test.Title;
                        currentTestGrade = $"{test.Grade} класс";

                        currentQuestionIndex = 0;
                        for (int i = 0; i < savedAnswers.Length; i++) savedAnswers[i] = "";

                        // Тотально удаляем карточки каталога из родительского контейнера перед запуском задач
                        List<Control> rem = new List<Control>();
                        foreach (Control c in parentContainer.Controls)
                        {
                            if (c.Name == "flpCatalogCards" || c.Name == "cbGradeFilter" ||
                                c.Name == "lblCatalogFilterTitle" || c.Name == "lblCatalogHeader" || c.Name == "btnGoToCabinet")
                            {
                                rem.Add(c);
                            }
                        }
                        foreach (Control c in rem) parentContainer.Controls.Remove(c);

                        // Активируем скрытые элементы теста Ивана
                        Control[] r = parentContainer.Controls.Find("rtbQuestion", true);
                        if (r.Length > 0) r[0].Visible = true;

                        Control[] t = parentContainer.Controls.Find("tbAnswer", true);
                        if (t.Length > 0) t[0].Visible = true;

                        Control[] n = parentContainer.Controls.Find("btnNext", true);
                        if (n.Length > 0) n[0].Visible = true;

                        quizTimer.Start();
                        LoadQuestions();
                        ShowCurrentQuestion();
                    };

                    pnlCard.Controls.Add(lblTitle);
                    pnlCard.Controls.Add(lblDesc);
                    pnlCard.Controls.Add(btnStart);
                    flpCards.Controls.Add(pnlCard);
                }
            };

            cbGrade.SelectedIndexChanged += (s, e) => {
                if (cbGrade.SelectedIndex >= 0)
                {
                    int grade = cbGrade.SelectedIndex + 4;
                    RenderCards(grade);
                }
            };

            // Убираем RenderCards(0); чтобы при запуске ничего не рисовалось
            flpCards.Controls.Clear();

        }






        // Событие клика по кнопке "Далее"
        private void btnNext_Click(object sender, EventArgs e)
        {
            // --- ПРЕДОХРАНИТЕЛЬ: Если открыт Каталог или Личный кабинет — не запускаем тест! ---
            if (this.Controls.Find("flpCatalogCards", true).Length > 0 ||
                this.Controls.Find("dgvCabinetHistory", true).Length > 0)
            {
                return;
            }
            // -------------------------------------------------------------------------------------

            // ... дальше идёт ваш старый код проверки логина и переключения вопросов ...


            // ====================================================================
            // ЭТАП 1: ОБРАБОТКА ОКНА АВТОРactivity ИВАНА (ВХОД В ПРИЛОЖЕНИЕ)
            // ====================================================================
            Control[] logins = Controls.Find("tbLogin", true);
            if (logins.Length > 0 && logins[0].Visible)
            {
                TextBox tbLogin = (TextBox)logins[0];
                Control[] passwords = Controls.Find("tbPassword", true);
                TextBox tbPassword = passwords.Length > 0 ? (TextBox)passwords[0] : null;

                if (string.IsNullOrWhiteSpace(tbLogin.Text) || tbPassword == null || string.IsNullOrWhiteSpace(tbPassword.Text))
                {
                    MessageBox.Show("Пожалуйста, заполните поля Логин и Пароль!", "Авторизация", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Прячем СТРОГО элементы ввода, саму форму и панели НЕ ТРОГАЕМ, чтобы не пропал белый экран!
                tbLogin.Visible = false;
                if (tbPassword != null) tbPassword.Visible = false;

                Control[] dImgL = Controls.Find("dynLabelLogin", true);
                if (dImgL.Length > 0) dImgL[0].Visible = false;

                Control[] dImgP = Controls.Find("dynLabelPassword", true);
                if (dImgP.Length > 0) dImgP[0].Visible = false;

                Control[] infoCards = Controls.Find("dynamicInfoCard", true);
                if (infoCards.Length > 0) infoCards[0].Visible = false;

                // --- ВЫЗЫВАЕМ НАШ КАТАЛОГ ТЕСТОВ ---
                this.ShowCatalogScreen();
                return;
            }


            // ====================================================================
            // ЭТАП 2: ПРОХОЖДЕНИЕ ТЕСТА (СОХРАНЕНИЕ ОТВЕТОВ «НА ЛЕТУ»)
            // ====================================================================
            if (currentQuestionIndex < questions.Count)
            {
                string userAnswer = "";
                Control[] answers = Controls.Find("tbAnswer", true);
                if (answers.Length > 0 && answers[0] is TextBox tbAns)
                {
                    userAnswer = tbAns.Text.Trim();

                    // Жестко сохраняем ответ в наш независимый массив памяти перед переходом!
                    if (savedAnswers != null && currentQuestionIndex < savedAnswers.Length)
                    {
                        savedAnswers[currentQuestionIndex] = userAnswer;
                    }
                }

                // Сохраняем в базу данных Ивана (для совместимости)
                questions[currentQuestionIndex].UserAnswer = userAnswer;

                // Шаг вперед к следующему вопросу
                currentQuestionIndex++;

                if (currentQuestionIndex < questions.Count)
                {
                    this.ShowCurrentQuestion();
                }
                else
                {
                    quizTimer.Stop();
                    CheckResults();
                }
            }
        }

        // Проверка результатов и автоматическое закрытие программы
        private void CheckResults()
        {
            int correctCount = 0;
            for (int i = 0; i < questions.Count; i++)
            {
                // Сравниваем сохраненный ответ ученика с правильным ответом из базы Ивана
                string ans = (savedAnswers != null && i < savedAnswers.Length) ? savedAnswers[i] : questions[i].UserAnswer;
                if (!string.IsNullOrEmpty(ans) && ans.Trim().Equals(questions[i].RightAnswer.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    correctCount++;
                }
            }

            int total = questions.Count > 0 ? questions.Count : 1;
            int percent = (int)Math.Round((double)correctCount / total * 100);
            string mark = percent >= 85 ? "5 (Отлично)" : (percent >= 65 ? "4 (Хорошо)" : (percent >= 45 ? "3 (Удовлетворительно)" : "2 (Неудовлетворительно)"));

            realAttempts.Insert(0, new string[] {
    currentTestTitle,
    currentTestGrade,
    DateTime.Now.ToString("dd.MM.yyyy"),
    $"{percent}% ({correctCount} из {total})",
    mark
});

            // Сохраняем обновленную историю на жесткий диск сразу после добавления новой попытки
            SaveHistoryToFile();



            MessageBox.Show($"Тест завершен!\nВаш результат: {correctCount} из {total} ({percent}%).\nОценка: {mark}", "Итоги ВПР", MessageBoxButtons.OK, MessageBoxIcon.Information);

            // 1. Скрываем элементы пройденного теста (вопрос, поле ввода, кубики)
            Control[] rtbs = this.Controls.Find("rtbQuestion", true);
            if (rtbs.Length > 0) rtbs[0].Visible = false;

            Control[] tbs = this.Controls.Find("tbAnswer", true);
            if (tbs.Length > 0) tbs[0].Visible = false;

            Control[] oldLabels = this.Controls.Find("dynamicAnsTitle", true);
            if (oldLabels.Length > 0) oldLabels[0].Visible = false;

            Control[] progressPanels = this.Controls.Find("pnlProgressTable", true);
            if (progressPanels.Length > 0) progressPanels[0].Visible = false;

            // 2. Переводим ученика в Личный кабинет вместо закрытия программы!
            ShowCabinetScreen();
        }


        // Секундомер таймера
        private void quizTimer_Tick(object sender, EventArgs e)
        {
            if (timeLeft > 0)
            {
                timeLeft--;
                int minutes = timeLeft / 60;
                int seconds = timeLeft % 60;

                Control[] timers = Controls.Find("labelTimer", true);
                if (timers.Length > 0)
                {
                    timers[0].Text = $"{minutes:00}:{seconds:00}";
                }
            }
            else
            {
                quizTimer.Stop();
                MessageBox.Show("Время, отведенное на тест, истекло!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                CheckResults();
            }
        }

        // Заглушки пустых событий для совместимости с дизайнером Windows Forms
        private void tbAnswer_TextChanged(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void tbUserFio_TextChanged(object sender, EventArgs e) { }
        private void labelAuthYear_Click(object sender, EventArgs e) { }
        private void labelAuthTitle_Click(object sender, EventArgs e) { }

        // Событие динамического выравнивания математических задач
        private void rtbQuestion_TextChanged(object sender, EventArgs e)
        {

        }

        private void tbAnswer_TextChanged_1(object sender, EventArgs e) { }
        private void ShowCabinetScreen()
        {
            Color maiTurquoise = Color.FromArgb(0, 140, 163);
            Color maiDarkText = Color.FromArgb(45, 52, 54);
            Color maiLightGray = Color.FromArgb(245, 246, 248);
            int bannerWidth = (int)(this.ClientSize.Width * 0.38);
            int whiteZoneWidth = this.ClientSize.Width - bannerWidth;

            // 1. Находим истинный контейнер Ивана (как в каталоге)
            Control parentContainer = this;
            Control[] findRtb = this.Controls.Find("rtbQuestion", true);
            if (findRtb.Length > 0 && findRtb[0].Parent != null)
            {
                parentContainer = findRtb[0].Parent;
            }

            // 2. Очищаем элементы каталога перед открытием ЛК
            List<Control> toRemove = new List<Control>();
            foreach (Control c in parentContainer.Controls)
            {
                if (c.Name == "flpCatalogCards" || c.Name == "cbGradeFilter" ||
                    c.Name == "lblCatalogFilterTitle" || c.Name == "lblCatalogHeader" ||
                    c.Name == "btnGoToCabinet" || c.Name == "dgvCabinetHistory" ||
                    c.Name == "btnCabinetBack" || c.Name == "lblCabinetHeader" ||
                    c.Name == "lblCabinetSubHeader")
                {
                    toRemove.Add(c);
                }
            }
            foreach (Control c in toRemove) parentContainer.Controls.Remove(c);
            foreach (Control c in toRemove) parentContainer.Controls.Remove(c);

            // --- ВСТАВЬТЕ ЭТИ 2 СТРОЧКИ ПРЯМО СЮДА ---
            Control[] nextBtns = this.Controls.Find("btnNext", true);
            if (nextBtns.Length > 0) nextBtns[0].Visible = false;
            // -----------------------------------------

            // 3. Заголовки Личного кабинета
            Label lblHeader = new Label
            {
                Name = "lblCabinetHeader",
                Text = "Личный кабинет ученика",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = maiDarkText,
                Location = new Point(40, 40),
                AutoSize = true
            };
            parentContainer.Controls.Add(lblHeader);

            Label lblSubHeader = new Label
            {
                Name = "lblCabinetSubHeader",
                Text = "История прохождения проверочных работ:",
                Font = new Font("Segoe UI Semibold", 11.5F, FontStyle.Bold),
                ForeColor = maiTurquoise,
                Location = new Point(40, 88),
                AutoSize = true
            };
            parentContainer.Controls.Add(lblSubHeader);

            // 4. Таблица истории попыток
            DataGridView dgvHistory = new DataGridView
            {
                Name = "dgvCabinetHistory",
                Location = new Point(40, 135),
                Size = new Size(whiteZoneWidth - 80, 320),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                TabIndex = 0
            };

            dgvHistory.EnableHeadersVisualStyles = false;
            dgvHistory.ColumnHeadersDefaultCellStyle.BackColor = maiTurquoise;
            dgvHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
            dgvHistory.ColumnHeadersHeight = 42;
            dgvHistory.DefaultCellStyle.Font = new Font("Segoe UI", 10.5F);
            dgvHistory.DefaultCellStyle.ForeColor = maiDarkText;
            dgvHistory.DefaultCellStyle.SelectionBackColor = Color.FromArgb(235, 245, 247);
            dgvHistory.DefaultCellStyle.SelectionForeColor = maiDarkText;
            dgvHistory.RowTemplate.Height = 38;

            dgvHistory.Columns.Add("TestName", "Вариант работы");
            dgvHistory.Columns.Add("Grade", "Класс");
            dgvHistory.Columns.Add("Date", "Дата сдачи");
            dgvHistory.Columns.Add("Result", "Результат");
            dgvHistory.Columns.Add("Mark", "Оценка");

            // Очищаем старые строки и выводим только реальные пройденные тесты
            dgvHistory.Rows.Clear();

            if (realAttempts.Count > 0)
            {
                foreach (var attempt in realAttempts)
                {
                    dgvHistory.Rows.Add(attempt[0], attempt[1], attempt[2], attempt[3], attempt[4]);
                }
            }
            else
            {
                // Если ученик зашел в кабинет до прохождения первого теста
                dgvHistory.Rows.Add("Вы еще не прошли ни одного варианта", "-", "-", "-", "-");
            }


            parentContainer.Controls.Add(dgvHistory);

            // 5. Кнопка возврата в каталог
            Button btnBackToCatalog = new Button
            {
                Name = "btnCabinetBack",
                Text = "⬅️ Вернуться в каталог",
                Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold),
                BackColor = maiLightGray,
                ForeColor = maiDarkText,
                Size = new Size(250, 45),
                Location = new Point(40, dgvHistory.Bottom + 20),
                FlatStyle = FlatStyle.Flat,
                TabIndex = 1
            };
            btnBackToCatalog.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200);
            btnBackToCatalog.Click += (s, e) => { ShowCatalogScreen(); };
            parentContainer.Controls.Add(btnBackToCatalog);
        }
        private readonly string historyFilePath = "vpr_history.txt";

        private void SaveHistoryToFile()
        {
            List<string> lines = new List<string>();
            foreach (var attempt in realAttempts)
            {
                // Склеиваем 5 колонок в одну строку через разделитель "|"
                lines.Add(string.Join("|", attempt));
            }
            File.WriteAllLines(historyFilePath, lines);
        }

        private void LoadHistoryFromFile()
        {
            if (File.Exists(historyFilePath))
            {
                realAttempts.Clear();
                string[] lines = File.ReadAllLines(historyFilePath);
                foreach (string line in lines)
                {
                    string[] parts = line.Split('|');
                    if (parts.Length == 5)
                    {
                        realAttempts.Add(parts);
                    }
                }
            }
        }
        // Глобальный перехват клавиш Enter и Esc для управления без мыши (Задача 3)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // 1. Клавиша ESC: быстрый возврат назад
            if (keyData == Keys.Escape)
            {
                // Если открыт Личный кабинет — возвращаемся в Каталог
                if (this.Controls.Find("dgvCabinetHistory", true).Length > 0)
                {
                    ShowCatalogScreen();
                    return true;
                }

                // Если идет тест — спрашиваем подтверждение и возвращаем в Каталог
                Control[] rtb = this.Controls.Find("rtbQuestion", true);
                if (rtb.Length > 0 && rtb[0].Visible)
                {
                    var res = MessageBox.Show("Завершить текущую попытку и вернуться в каталог?", "Выход в меню", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (res == DialogResult.Yes)
                    {
                        quizTimer.Stop();
                        ShowCatalogScreen();
                    }
                    return true;
                }
            }

            // 2. Клавиша ENTER: нажатие на кнопку "Далее" в тесте или подтверждение логина
            if (keyData == Keys.Enter)
            {
                // Если фокус уже на какой-то кнопке (например, в каталоге) — разрешаем ей сработать самой
                if (this.ActiveControl is Button)
                {
                    return base.ProcessCmdKey(ref msg, keyData);
                }

                // Иначе нажимаем кнопку "Далее" (работает и на экране логина, и внутри теста)
                Control[] nextBtns = this.Controls.Find("btnNext", true);
                if (nextBtns.Length > 0 && nextBtns[0].Visible && nextBtns[0] is Button btnNext)
                {
                    btnNext.PerformClick();
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

    } // Конец класса Form1


    // =========================================================================
    // 2. ВСПОМОГАТЕЛЬНЫЙ КЛАСС ДЛЯ СТРУКТУРЫ ВОПРОСА ВПР
    // =========================================================================
    public class VprQuestion
    {
        public string QuestionText { get; set; } // Текст задачи
        public string RightAnswer { get; set; }  // Правильный ответ для автоматической проверки
        public string UserAnswer { get; set; }   // Сохраненный ответ ученика

        public VprQuestion(string text, string answer)
        {
            QuestionText = text;
            RightAnswer = answer;
            UserAnswer = ""; // Изначально пустая строка
        }
    }
}
