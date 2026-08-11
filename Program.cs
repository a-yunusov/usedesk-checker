using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Timer = System.Windows.Forms.Timer;
using System.Windows.Forms;
using System.Reflection;

public class AppConfig
{
    public int AgentId { get; set; }
    public string ApiToken { get; set; }
}

public class Ticket
{
    public int Id { get; set; }
    public string Subject { get; set; }
    public int Client_id { get; set; }
    public string Client_name { get; set; }
    public int? Assignee_id { get; set; }
    public int? Group { get; set; }
    public int Status { get; set; }
    public string Created_at { get; set; }
    public string Last_updated_at { get; set; }
    public string Last_comment { get; set; }
    public string Rights { get; set; }
    public string Remind_at { get; set; }
}

// Скрытая главная форма — управляет всем приложением
public class MainForm : Form
{
    private static readonly HttpClient client = new HttpClient();
    private const string ApiUrl = "https://api.usedesk.ru/tickets";
    private const int CheckIntervalMs = 60000;

    private AppConfig config;
    private Timer checkTimer;
    private Ticket[] lastTickets = null;
    private NotifyIcon trayIcon;
    private static readonly string ConfigFile = Path.Combine(AppContext.BaseDirectory, "config.json");

    public MainForm()
    {
        // Делаем форму полностью невидимой
        this.ShowInTaskbar = false;
        this.WindowState = FormWindowState.Minimized;
        this.Load += MainForm_Load;
    }

    private async void MainForm_Load(object sender, EventArgs e)
    {
        this.Hide();          // главная форма невидима, приложение живёт в трее
        InitializeTray();

        config = LoadConfig();
        if (config == null && !OpenSettings())
        {
            Application.Exit();   // конфиг нет и настройки отменили
            return;
        }

        await CheckTicketsAsync();

        checkTimer = new Timer { Interval = CheckIntervalMs };
        checkTimer.Tick += async (s, e) => await CheckTicketsAsync();
        checkTimer.Start();
    }

    private void InitializeTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Настройки…", null, (s, e) =>
        {
            if (OpenSettings())
                _ = CheckTicketsAsync();   // сразу проверить с новыми данными
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (s, e) => Application.Exit());

        trayIcon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "Usedesk Checker",
            ContextMenuStrip = menu,
            Visible = true
        };
    }

    private Icon LoadIcon()
    {
        try
        {
            using var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("UsedeskChecker.tray.ico");
            if (stream != null)
                return new Icon(stream);
        }
        catch { }
        return SystemIcons.Application; // запасной вариант, если ресурс не нашёлся
    }

    // Открывает диалог настроек. true — если сохранили, false — если отменили
    private bool OpenSettings()
    {
        using (var dlg = new SettingsForm(config))
        {
            if (dlg.ShowDialog() != DialogResult.OK)
                return false;

            config = dlg.NewConfig;
            SaveConfig(config);
            lastTickets = null;
            return true;
        }
    }

    private void SaveConfig(AppConfig cfg)
    {
        File.WriteAllText(ConfigFile, JsonSerializer.Serialize(cfg, AppJsonContext.Default.AppConfig));
    }

    private async Task CheckTicketsAsync()
    {
        try
        {
            var formData = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("api_token", config.ApiToken),
                new KeyValuePair<string, string>("fstatus", "8,1"),
                new KeyValuePair<string, string>("fassigned[0][assignee_id]", config.AgentId.ToString())
            });

            var response = await client.PostAsync(ApiUrl, formData);
            if (!response.IsSuccessStatusCode) return;

            var responseBody = await response.Content.ReadAsStringAsync();
            var tickets = JsonSerializer.Deserialize(responseBody, AppJsonContext.Default.TicketArray);

            var notification = Application.OpenForms
                .OfType<NotificationForm>()
                .FirstOrDefault();

            if (tickets != null && tickets.Length > 0)
            {
                if (notification != null)
                {
                    // Окно открыто: обновляем ТОЛЬКО если список изменился
                    if (!AreTicketsEqual(lastTickets, tickets))
                        notification.UpdateContent("Новые тикеты:", tickets);
                    // Иначе не трогаем — окно продолжает висеть
                }
                else
                {
                    // Тикеты есть, а окно закрыто — показываем снова
                    new NotificationForm("Новые тикеты:", tickets).Show();
                }
                lastTickets = tickets;
            }
            else
            {
                // Открытых тикетов не осталось — закрываем окно
                notification?.Close();
                lastTickets = null;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при проверке тикетов: {ex.Message}");
        }
    }

    private bool AreTicketsEqual(Ticket[] oldTickets, Ticket[] newTickets)
    {
        if (oldTickets == null) return false;
        if (oldTickets.Length != newTickets.Length) return false;

        var oldIds = oldTickets.Select(t => t.Id).OrderBy(id => id);
        var newIds = newTickets.Select(t => t.Id).OrderBy(id => id);

        return oldIds.SequenceEqual(newIds);
    }

    private string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "Без темы";
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "…";
    }

    private AppConfig LoadConfig()
    {
        try
        {
            if (!File.Exists(ConfigFile))
            {
                Console.WriteLine($"Файл {ConfigFile} не найден.");
                return null;
            }

            var json = File.ReadAllText(ConfigFile);
            var config = JsonSerializer.Deserialize(json, AppJsonContext.Default.AppConfig);

            if (string.IsNullOrWhiteSpace(config?.ApiToken))
            {
                Console.WriteLine("API-токен не указан в config.json");
                return null;
            }

            return config;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка чтения конфига: {ex.Message}");
            return null;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            checkTimer?.Stop();
            checkTimer?.Dispose();
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
        }
        base.Dispose(disposing);
    }
}

public static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}