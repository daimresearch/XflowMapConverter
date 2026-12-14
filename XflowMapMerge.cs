using System.Text.Json.Nodes;

namespace XflowMapConverter;

internal static class XflowMapMerge
{
    private static readonly (string Section, string[] Keys)[] Collections =
    [
        ("machine", ["Id"]),
        ("machineConfig", ["Id"]),
        ("machineStk3ds", ["Id"]),
        ("zone", ["MachineId", "Id"]),
        ("pool", ["Id"]),
        ("transportDomain", ["Id"]),
        ("unit", ["MachineId", "Id"]),
        ("unitPort", ["MachineId", "Id"]),
        ("poolMember", ["PoolId", "MachineId", "UnitId"]),
        ("transportDomainMember", ["TransportDomainId", "MachineId", "UnitId"]),
        ("node", ["MachineId", "UnitPhysicalId"]),
        ("segment", ["MachineId", "StartNodeId", "EndNodeId"])
    ];

    public static JsonObject Apply(JsonObject existing, JsonObject generated)
    {
        if (existing["schema"]?.GetValue<string>() != "xflowmap-v1.0")
            throw new InvalidDataException("기존 맵의 schema는 xflowmap-v1.0이어야 합니다.");

        foreach (var (section, keys) in Collections)
        {
            if (!existing.ContainsKey(section))
                existing[section] = new JsonArray();

            if (existing[section] is not JsonArray target)
                throw new InvalidDataException($"기존 맵의 {section}은 배열이어야 합니다.");

            MergeRows(section, keys, target, generated[section]!.AsArray());
        }

        foreach (var (key, value) in generated)
        {
            if (!existing.ContainsKey(key))
                existing[key] = value?.DeepClone();
        }

        if (existing["info"] is not JsonObject info)
            throw new InvalidDataException("기존 맵의 info는 객체여야 합니다.");

        info["name"] = generated["info"]!["name"]!.DeepClone();
        return existing;
    }

    private static void MergeRows(string section, string[] keys, JsonArray target, JsonArray generated)
    {
        var rowsByKey = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        var segmentIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var item in target.OfType<JsonObject>())
        {
            var key = ReadKey(item, keys);
            if (key != null && !rowsByKey.TryAdd(key, item))
                throw new InvalidDataException($"기존 맵의 {section}에 중복된 키가 있습니다. ({key})");

            if (section == "segment" && item["Id"] is JsonValue id)
                segmentIds.Add(id.ToJsonString());
        }

        var nextSegmentId = 1;
        foreach (var row in generated.OfType<JsonObject>())
        {
            var key = ReadKey(row, keys)!;
            if (rowsByKey.TryGetValue(key, out var existing))
            {
                foreach (var (field, value) in row)
                {
                    if (field != "Custom" && (section != "segment" || field != "Id"))
                        existing[field] = value?.DeepClone();
                }
                continue;
            }

            var added = (JsonObject)row.DeepClone();
            if (section == "segment")
            {
                string id;
                do
                {
                    id = $"seg{nextSegmentId++}";
                }
                while (!segmentIds.Add(JsonValue.Create(id)!.ToJsonString()));
                added["Id"] = id;
            }

            target.Add(added);
            rowsByKey.Add(key, added);
        }
    }

    private static string? ReadKey(JsonObject row, string[] fields)
    {
        var values = new JsonArray();
        foreach (var field in fields)
        {
            if (row[field] is not JsonValue value)
                return null;
            values.Add(value.DeepClone());
        }

        return values.ToJsonString();
    }
}
