using System.Text.Json;
using System.Text.Encodings.Web;

namespace XflowMapConverter;

internal sealed class ConverterSettings
{
    public MachineSettings Machine { get; set; } = new();

    public PoolSettings Pool { get; set; } = new();

    public TransportDomainSettings TransportDomain { get; set; } = new();
}

internal sealed class MachineSettings
{
    public string Id { get; set; } = "AMR3DS";
    public string Model { get; set; } = "AMR3DS_AMR";
    public string Kind { get; set; } = "STK3DS";
    public string Alias { get; set; } = "AMR3DS";
    public string ControllerName { get; set; } = "AMR3DS";
    public string Vendor { get; set; } = "DAIM";
    public string DriverType { get; set; } = "GraphQL";
    public bool Disabled { get; set; }
    public bool Inactive { get; set; }
    public bool SyncRequired { get; set; } = true;
}

internal sealed class PoolSettings
{
    public int Id { get; set; } = 1;
    public string Name { get; set; } = "AMR3DS";
    public string MachineKind { get; set; } = "AMRSYS";
}

internal sealed class TransportDomainSettings
{
    public int Id { get; set; } = 1;
    public string Name { get; set; } = "AMR3DS";
    public string MachineKind { get; set; } = "AMR3DS";
    public List<string> AllowedCarrierTypes { get; set; } = new() { "Pallet" };
}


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
            var json = File.ReadAllText(FilePath);

            return JsonSerializer.Deserialize<ConverterSettings>(
                       json,
                       JsonOptions)
                   ?? new ConverterSettings();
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

    public static void Save(ConverterSettings settings)
    {
        var json = JsonSerializer.Serialize(
            settings,
            JsonOptions);

        File.WriteAllText(FilePath, json);
    }
}