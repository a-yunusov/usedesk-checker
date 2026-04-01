// Пространства имён для работы с графикой и формами
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Класс всплывающего уведомления
// Появляется в правом нижнем углу, показывает список тикетов
public class NotificationForm : Form
{
    // Таймер для автоматического закрытия окна через 59 секунд
    private System.Windows.Forms.Timer closeTimer;
    // Контейнер для размещения заголовка и строк с тикетами
    private FlowLayoutPanel contentPanel;

    // Конструктор: создаёт окно с заголовком и списком тикетов
    public NotificationForm(string title, string ticketInfo, Ticket[] tickets)
    {
        // Настройки формы
        this.Text = ""; // Нет заголовка
        this.Size = new Size(220, 120); // Размер окна
        this.StartPosition = FormStartPosition.Manual; // Своя позиция
        this.FormBorderStyle = FormBorderStyle.None; // Без рамок
        this.BackColor = Color.FromArgb(51, 51, 51); // Серый фон
        this.Opacity = 0.9; // Прозрачность
        this.ShowInTaskbar = false; // Не показывать в панели задач

        // Позиционирование: правый нижний угол экрана
        var screen = Screen.PrimaryScreen.WorkingArea;
        this.Location = new Point(
            screen.Right - this.Width - 0, // Прижато к правому краю
            screen.Bottom - this.Height - 0 // Прижато к нижнему краю
        );

        // Панель для вертикального размещения элементов
        contentPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(12, 12, 12, 30),
            BackColor = Color.Transparent
        };

        // Заголовок уведомления
        var headerLabel = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };
        contentPanel.Controls.Add(headerLabel);

        // Добавляем каждую строку тикета
        foreach (var ticket in tickets)
        {
            var ticketLabel = new Label
            {
                // Отображаем ID и сокращённую тему
                Text = $"# {ticket.Id} - {Truncate(ticket.Subject, 17)}",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.White,
                AutoSize = true,
                Cursor = Cursors.Hand, // Курсор "рука"
                Margin = new Padding(0, 2, 0, 2),
                Tag = ticket.Id // Сохраняем ID для открытия в браузере
            };

            // При наведении — подчёркивание
            ticketLabel.MouseEnter += (s, e) =>
            {
                var lbl = (Label)s;
                lbl.Font = new Font(lbl.Font, FontStyle.Underline);
            };

            // При уходе — снятие подчёркивания
            ticketLabel.MouseLeave += (s, e) =>
            {
                var lbl = (Label)s;
                lbl.Font = new Font(lbl.Font, FontStyle.Regular);
            };

            // При клике — открываем тикет в браузере
            ticketLabel.Click += (s, e) =>
            {
                int id = (int)((Label)s).Tag;
                OpenInBrowser(id);
                this.Close(); // Закрываем уведомление
            };

            contentPanel.Controls.Add(ticketLabel);
        }

        // Добавляем панель на форму
        this.Controls.Add(contentPanel);

        // Обработчик клика по любой области окна
        this.MouseClick += (s, e) =>
        {
            // Получаем контрол, по которому кликнули
            var clicked = this.GetChildAtPoint(e.Location);
            // Если клик НЕ по строке с тикетом — закрываем окно
            if (clicked == null || !IsTicketLabel(clicked))
                this.Close();
        };

        // Таймер: закрыть окно через 59 секунд
        closeTimer = new System.Windows.Forms.Timer();
        closeTimer.Interval = 59000;
        closeTimer.Tick += (s, e) => this.Close();
        closeTimer.Start();
    }

    // Обновляет содержимое уведомления (при появлении новых тикетов)
    public void UpdateContent(string title, string message, Ticket[] tickets)
    {
        if (contentPanel == null) return;

        contentPanel.Controls.Clear();

        var headerLabel = new Label
        {
            Text = title,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        };
        contentPanel.Controls.Add(headerLabel);

        foreach (var ticket in tickets)
        {
            var ticketLabel = new Label
            {
                Text = $"# {ticket.Id} — {Truncate(ticket.Subject, 35)}",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.Black, // Ошибка: лучше White
                AutoSize = true,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 2, 0, 2),
                Tag = ticket.Id
            };

            ticketLabel.MouseEnter += (s, e) =>
            {
                var lbl = (Label)s;
                lbl.Font = new Font(lbl.Font, FontStyle.Underline);
            };

            ticketLabel.MouseLeave += (s, e) =>
            {
                var lbl = (Label)s;
                lbl.Font = new Font(lbl.Font, FontStyle.Regular);
            };

            ticketLabel.Click += (s, e) =>
            {
                int id = (int)((Label)s).Tag;
                OpenInBrowser(id);
                this.Close();
            };

            contentPanel.Controls.Add(ticketLabel);
        }
    }

    // Перезапускает таймер закрытия (при обновлении)
    public void RestartTimer()
    {
        closeTimer?.Stop();
        closeTimer?.Start();
    }

    // Проверяет, является ли контрол строкой с тикетом
    private bool IsTicketLabel(Control control)
    {
        return control is Label label && label.Tag != null;
    }

    // Открывает тикет в браузере по умолчанию
    private void OpenInBrowser(int ticketId)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = $"https://secure.usedesk.ru/tickets/{ticketId}",
                UseShellExecute = true // Обязательно для URL
            });
        }
        catch { }
    }

    // Обрезает строку, если она длиннее maxLength
    private string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "Без темы";
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "…";
    }

    // Делает окно поверх всех (но не добавляет в панель задач)
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000008;  // WS_EX_TOPMOST — поверх всех окон
            // cp.ExStyle |= 0x00000020;  // WS_EX_TOOLWINDOW — закомментирован, чтобы клики работали
            return cp;
        }
    }

    // Освобождает ресурсы таймера при удалении формы
    protected override void Dispose(bool disposing)
    {
        if (disposing && closeTimer != null)
        {
            closeTimer.Stop();
            closeTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}