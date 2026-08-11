using System.Text.Json.Serialization;

// Source generator для JSON: делает сериализацию безопасной для trimming.
// Без него при сборке с PublishTrimmed свойства моделей могут быть вырезаны.
[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, WriteIndented = true)]
[JsonSerializable(typeof(Ticket[]))]
[JsonSerializable(typeof(AppConfig))]
internal partial class AppJsonContext : JsonSerializerContext
{
}