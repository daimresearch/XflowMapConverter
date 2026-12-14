using System.Text.Json;
using System.Text.Encodings.Web;

namespace XflowMapConverter;

internal static class SettingsStore
{
    private static readonly string FilePath =
        Path.Combine(
            AppContext.BaseDirectory,
            "map-converter.settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static ConverterSettings Load()
    {
        if (!File.Exists(FilePath))
        {
            return new ConverterSettings();
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
            var root = document.RootElement;
            var settings = root.Deserialize<ConverterSettings>(JsonOptions) ?? new ConverterSettings();

            if (root.ValueKind == JsonValueKind.Object)
            {
                MigrateLegacyItem(root, "pools", "pool", settings.Pools);
                MigrateLegacyItem(root, "transportDomains", "transportDomain", settings.TransportDomains);
            }

            return settings;
        }
        catch (JsonException)
        {
            // JSON 형식이 잘못된 경우 기본값으로 시작
            return new ConverterSettings();
        }
        catch (IOException)
        {
            // 파일을 읽을 수 없는 경우 기본값으로 시작
            return new ConverterSettings();
        }
    }

    private static void MigrateLegacyItem<T>(JsonElement root, string arrayName, string itemName, List<T> items)
    {
        if (root.EnumerateObject().Any(property => property.Name.Equals(arrayName, StringComparison.OrdinalIgnoreCase)))
            return;

        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals(itemName, StringComparison.OrdinalIgnoreCase) &&
                property.Value.Deserialize<T>(JsonOptions) is { } item)
            {
                items.Clear();
                items.Add(item);
                return;
            }
        }
    }

    public static void Save(ConverterSettings settings)
    {
        var json = JsonSerializer.Serialize(
            settings,
            JsonOptions);

        File.WriteAllText(FilePath, json);
    }
}