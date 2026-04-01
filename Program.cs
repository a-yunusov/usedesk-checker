// Подключаем пространства имён для работы с HTTP, JSON, асинхронностью и GUI
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

// Хранение данных из config.json
public class AppConfig
{
    public int AgentId { get; set; }
    public string ApiToken { get; set; }
}

// Основной класс программы — точка входа и логика проверки тикетов
public class Program
{
    // Единый экземпляр HttpClient для всех запросов (рекомендуется)
    private static readonly HttpClient client = new HttpClient();
    // URL API Usedesk для получения тикетов
    private const string ApiUrl = "https://api.usedesk.ru/tickets";
    // Интервал между проверками — 60 секунд (1 минута)
    private const int CheckIntervalMs = 60000;
    // Ссылка на текущее активное всплывающее окно (чтобы не создавать несколько)
    private static NotificationForm activeNotification = null;

    // Главная точка входа в приложение
    // [STAThread] — обязательно для Windows Forms (работа с GUI в одном потоке)
    [STAThread]
    static async Task Main(string[] args)
    {
        // Инициализация графической подсистемы Windows Forms
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Загружаем конфигурацию из файла config.json
        var config = LoadConfig();
        if (config == null)
        {
            MessageBox.Show(
                "Не удалось загрузить config.json.\nУбедитесь, что файл существует и содержит корректные данные.",
                "Ошибка конфигурации",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        // Бесконечный цикл: проверяем тикеты каждую минуту
        while (true)
        {
            try
            {
                // Формируем тело POST-запроса
                var formData = new FormUrlEncodedContent(new[]
                {
                    // Обязательный параметр: токен API
                    new KeyValuePair<string, string>("api_token", config.ApiToken),
                    // Фильтр: статусы "Новый" (8) и "Открыт" (1)
                    new KeyValuePair<string, string>("fstatus", "8,1"),
                    // Фильтр: только тикеты, назначенные на меня (агент с ID из config.json)
                    new KeyValuePair<string, string>("fassigned[0][assignee_id]", config.AgentId.ToString())
                });
                // Отправляем запрос к API
                var response = await client.PostAsync(ApiUrl, formData);
                // Если запрос успешен (200 OK)
                if (response.IsSuccessStatusCode)
                {
                    // Читаем тело ответа как строку
                    var responseBody = await response.Content.ReadAsStringAsync();
                    // Настройки десериализации JSON (регистронезависимость)
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    // Преобразуем JSON в массив объектов Ticket
                    var tickets = JsonSerializer.Deserialize<Ticket[]>(responseBody, options);
                    // Если есть тикеты — показываем уведомление
                    if (tickets != null && tickets.Length > 0)
                    {
                        // Формируем текст: список тикетов (ID + сокращённая тема)
                        var ticketList = string.Join("\n", tickets.Select(t =>
                            $"# {t.Id} — {Truncate(t.Subject, 35)}"));
                        // Показываем всплывающее окно
                        ShowNotification("Новые тикеты:", ticketList, tickets);
                    }
                }
            }
            catch
            {
                // Игнорируем все ошибки (сеть, API, JSON) — продолжаем цикл
            }
            // Ждём 60 секунд перед следующей проверкой
            await Task.Delay(CheckIntervalMs);
        }
    }

    // Показывает всплывающее уведомление
    // Если уже есть активное — обновляет его
    static void ShowNotification(string title, string message, Ticket[] tickets)
    {
        // Запускаем в фоновом потоке, чтобы не блокировать основной цикл
        Task.Run(() =>
        {
            try
            {
                // Если уведомление уже открыто — обновляем его содержимое
                if (activeNotification != null && !activeNotification.IsDisposed)
                {
                    // Invoke — безопасный вызов из фонового потока в UI
                    activeNotification.Invoke((MethodInvoker)delegate
                    {
                        // Передаём новые данные
                        activeNotification.UpdateContent(title, message, tickets);
                        // Перезапускаем таймер закрытия
                        activeNotification.RestartTimer();
                    });
                }
                else
                {
                    // Создаём новое окно
                    var notification = new NotificationForm(title, message, tickets);
                    activeNotification = notification;
                    // Показываем
                    notification.Show();
                    // Цикл для обработки событий Windows (чтобы окно не "висело")
                    while (!notification.IsDisposed)
                    {
                        if (notification.Visible) Application.DoEvents();
                        Task.Delay(50).Wait();
                    }
                    // Очищаем ссылку после закрытия
                    if (activeNotification == notification)
                        activeNotification = null;
                }
            }
            catch
            {
                // Игнорируем ошибки показа (редко, но бывает)
            }
        });
    }

    // Обрезает строку, если она длиннее maxLength, добавляя "…"
    static string Truncate(string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return "Без темы";
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "…";
    }

    // Загружает конфигурацию из файла config.json
    static AppConfig LoadConfig()
    {
        const string ConfigFile = "config.json";

        try
        {
            if (!File.Exists(ConfigFile))
            {
                Console.WriteLine($"Файл {ConfigFile} не найден.");
                return null;
            }

            var json = File.ReadAllText(ConfigFile);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var config = JsonSerializer.Deserialize<AppConfig>(json, options);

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
}

// Модель тикета — соответствует структуре JSON из Usedesk API
public class Ticket
{
    public int Id { get; set; }
    public string Subject { get; set; }
    public int Client_id { get; set; }
    public string Client_name { get; set; }
    public int? Assignee_id { get; set; } // Может быть null (не назначен)
    public int? Group { get; set; }
    public int Status { get; set; }
    public string Created_at { get; set; }
    public string Last_updated_at { get; set; }
    public string Last_comment { get; set; }
    public string Rights { get; set; }
    public string Remind_at { get; set; }
}