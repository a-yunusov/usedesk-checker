using System;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;

public class NotificationForm : Form
{
    private FlowLayoutPanel contentPanel;

    public NotificationForm(string title, Ticket[] tickets)
    {
        this.Text = "";
        this.StartPosition = FormStartPosition.Manual;
        this.FormBorderStyle = FormBorderStyle.None;
        this.BackColor = Color.FromArgb(51, 51, 51);
        this.Opacity = 0.9;
        this.ShowInTaskbar = false;
        this.Size = new Size(220, 120); // исходная ширина

        // 1. В инициализации contentPanel добавь AutoScroll:
        contentPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true,          // ← добавить
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(12, 12, 12, 12),
            BackColor = Color.Transparent
        };
        this.Controls.Add(contentPanel);

        UpdateContent(title, tickets);

        // Прижато к правому нижнему углу БЕЗ зазоров
        var screen = Screen.PrimaryScreen.WorkingArea;
        this.Location = new Point(
            screen.Right - this.Width,
            screen.Bottom - this.Height);

        this.MouseClick += (s, e) =>
        {
            var clicked = this.GetChildAtPoint(e.Location);
            if (clicked == null || !IsTicketLabel(clicked))
                this.Close();
        };
    }

public void UpdateContent(string title, Ticket[] tickets)
{
    if (contentPanel == null) return;
    contentPanel.Controls.Clear();

    contentPanel.Controls.Add(new Label
    {
        Text = title,
        Font = new Font("Segoe UI", 9, FontStyle.Bold),
        ForeColor = Color.White,
        AutoSize = true,
        Margin = new Padding(0, 0, 0, 8)
    });

    var labelFont = new Font("Segoe UI", 9);
    int lineHeight = TextRenderer.MeasureText("Тест", labelFont).Height;
    // Ширина текста = ширина окна минус боковые отступы панели
    int maxWidth = this.ClientSize.Width - contentPanel.Padding.Horizontal;

    foreach (var ticket in tickets)
    {
        var ticketLabel = new Label
        {
            Text = $"# {ticket.Id} — {CleanSubject(ticket.Subject)}",
            Font = labelFont,
            ForeColor = Color.White,
            AutoSize = false,      // фиксированный размер — переносов нет
            AutoEllipsis = true,   // всё, что не влезло, заменяется на "…"
            Width = maxWidth,
            Height = lineHeight,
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
            OpenInBrowser((int)((Label)s).Tag);
            this.Close();
        };

        contentPanel.Controls.Add(ticketLabel);
    }

        // Высота подстраивается под количество тикетов (минимум 120)
        // 2. В UpdateContent замени хвост (расчёт высоты) на:
        var screen = Screen.PrimaryScreen.WorkingArea;

        int height = contentPanel.Padding.Vertical;
        foreach (Control c in contentPanel.Controls)
            height += c.Height + c.Margin.Vertical;

        // Не выше экрана, не ниже 120
        this.Height = Math.Min(screen.Height - 20, Math.Max(120, height));

        // Заново прижимаем к углу — окно растёт вверх, а не за экран
        this.Location = new Point(screen.Right - this.Width, screen.Bottom - this.Height);
    }

    // И добавляешь метод рядом с Truncate:
    private string CleanSubject(string subject)
    {
        if (string.IsNullOrEmpty(subject)) return "Без темы";

        // Удаляет "[Ticket#123456]" в начале темы (регистр не важен)
        var cleaned = Regex.Replace(subject, @"^\s*\[Ticket#\d+\]\s*", "", RegexOptions.IgnoreCase);

        return string.IsNullOrWhiteSpace(cleaned) ? "Без темы" : cleaned;
    }

    private bool IsTicketLabel(Control control)
    {
        return control is Label label && label.Tag != null;
    }

    private void OpenInBrowser(int ticketId)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = $"https://secure.usedesk.ru/tickets/{ticketId}",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не удалось открыть браузер: {ex.Message}");
        }
    }

    private string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "Без темы";
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "…";
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x00000008; // WS_EX_TOPMOST — поверх всех окон
            return cp;
        }
    }
}