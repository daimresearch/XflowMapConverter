using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;

namespace XflowMapConverter;

internal static class MapConverter
{
    private static readonly JsonSerializerOptions OutputOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void Convert(
        string inputPath, string outputPath, string mapName, ConverterSettings settings, string? baseMapPath = null)
    {
        if (string.IsNullOrWhiteSpace(settings.Machine.Id))
            throw new InvalidDataException("Machine Id를 입력하세요.");

        var fullOutputPath = Path.GetFullPath(outputPath);
        if (IsOutputPath(inputPath, fullOutputPath) ||
            (baseMapPath != null && IsOutputPath(baseMapPath, fullOutputPath)))
            throw new InvalidOperationException("입력 파일과 다른 경로에 저장하세요.");

        var ports = XmsPortReader.Read(ReadObject(inputPath));
        var generated = XflowMapProjection.Project(mapName, ports, settings);
        var result = baseMapPath == null
            ? generated
            : XflowMapMerge.Apply(ReadObject(baseMapPath), generated);

        var json = result.ToJsonString(OutputOptions) + Environment.NewLine;
        var tempPath = Path.Combine(Path.GetDirectoryName(fullOutputPath)!, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, fullOutputPath, overwrite: true);
        }
        finally
        {
            File.Delete(tempPath);
        }
    }

    private static bool IsOutputPath(string inputPath, string fullOutputPath) =>
        string.Equals(Path.GetFullPath(inputPath), fullOutputPath, StringComparison.OrdinalIgnoreCase);

    private static JsonObject ReadObject(string path) =>
        JsonNode.Parse(File.ReadAllText(path)) as JsonObject
        ?? throw new InvalidDataException($"JSON의 루트는 객체여야 합니다. ({path})");
}
