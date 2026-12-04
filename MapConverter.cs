using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace XflowMapConverter;

internal static class MapConverter {

    public static void Convert(string inputPath, string outputPath, string mapName, ConverterSettings machineSettings)
    {
        var source = LoadSource(inputPath);

        var sourceNodes = GetSourceNodes(source);
        var sourcePorts = GetSourcePorts(source);

        var ports = CreatePorts(sourceNodes, sourcePorts);

        var output = BuildOutput(mapName, ports, machineSettings);

        File.WriteAllText(outputPath, SerializeMap(output));
    }

    private static JsonObject BuildOutput(string mapName, IReadOnlyList<Port> ports, ConverterSettings machineSettings)
    {
        var machineId = machineSettings.Machine.Id;
        //var units = CreateUnits(ports);
        //var unitPorts = CreateUnitPorts(ports);
        //var nodes = CreateNodes(ports);
        //var poolMembers = CreatePoolMembers(ports);
        //var transportDomainMember = CreateTransportDomainMembers(ports);
        //var segments = CreateSegments(ports);

        return new JsonObject
        {
            ["schema"] = "xflowmap-v1.0",

            ["info"] = new JsonObject
            {
                ["name"] = mapName,
                ["version"] = "1",
                ["revision"] = 0
            },

            ["constraints"] = new JsonObject
            {
                ["mapMaxWidth"] = 108694,
                ["mapMaxHeight"] = 49616,
                ["mapMaxDepth"] = 0
            },

            ["factory"] = new JsonArray(
                new JsonObject
                {
                    ["FactoryName"] = $"{mapName}_FACTORY"
                }),

            ["machine"] = CreateMachines(machineSettings.Machine),
            ["machineConfig"] = CreateMachineConfig(machineSettings.Machine),
            ["machineStk3ds"] = CreateMachineStk3ds(machineSettings.Machine),
            ["physicalUnitGroup"] = new JsonArray(),
            ["unitEquivalence"] = new JsonArray(),
            ["zone"] = CreateZone(ports.Count, machineId),
            ["pool"] = CreatePool(machineSettings.Pool),
            ["transportDomain"] = CreateTransportDomains(machineSettings.TransportDomain),

            ["unit"] = CreateUnits(ports, machineId),
            ["unitPort"] = CreateUnitPorts(ports, machineId),
            ["poolMember"] = CreatePoolMembers(ports, machineId, machineSettings.Pool),
            ["transportDomainMember"] = CreateTransportDomainMembers(ports, machineId, machineSettings.TransportDomain),
            ["node"] = CreateNodes(ports, machineId),
            ["segment"] = CreateSegments(ports, machineId)
        };
    }

    private static JsonObject LoadSource(string inputPath)
    {
        return JsonNode.Parse(File.ReadAllText(inputPath))?.AsObject()
            ?? throw new InvalidDataException("입력 JSON의 root는 object여야 합니다.");
    }

    private static JsonArray GetSourceNodes(JsonObject source)
    {
        return source["nodes"]?.AsArray()
            ?? throw new InvalidDataException("입력 JSON에 nodes가 없습니다.");
    }

    private static JsonArray GetSourcePorts(JsonObject source)
    {
        return source["ports"]?.AsArray()
            ?? throw new InvalidDataException("입력 JSON에 ports가 없습니다.");
    }

    private static IReadOnlyList<Port> CreatePorts(JsonArray sourceNodes, JsonArray sourcePorts)
    {
        var nodesById = sourceNodes.ToDictionary(
            node => node!["id"]!.GetValue<string>(),
            node => node!.AsObject());

        return sourcePorts
            .Select(portNode =>
            {
                var port = portNode!.AsObject();

                var kind = port["kind"]?.GetValue<string>() ?? throw new InvalidDataException("포트 kind가 없습니다.");

                if (kind is not ("Buffer" or "Station"))
                {
                    throw new InvalidDataException($"지원하지 않는 포트 kind: {kind}");
                }

                var sourceId = port["id"]!.GetValue<string>();
                //var idPrefix = kind == "Buffer" ? "B" : "S";
                //var id = idPrefix + sourceId.TrimEnd('_');
                var id = sourceId;

                var sourceNodeId = port["nodeId"]!.GetValue<string>();

                if (!nodesById.TryGetValue(sourceNodeId, out var sourceNode))
                {
                    throw new InvalidDataException($"포트 {sourceId}에 연결된 node {sourceNodeId}를 찾을 수 없습니다.");
                }

                return new Port(
                    id,
                    kind,
                    sourceNodeId,
                    (int)Math.Round(sourceNode["x"]!.GetValue<double>()),
                    (int)Math.Round(sourceNode["y"]!.GetValue<double>()));
            })
            .OrderBy(port => port.Kind == "Buffer" ? 0 : 1)
            //.ThenBy(port => port.Number)
            .ThenBy(port => port.Id)
            .ToList();
    }

    private static JsonArray CreateUnits(IReadOnlyList<Port> ports, string machineId)
    {
        return new JsonArray(
            ports.Select(port => (JsonNode)new JsonObject
            {
                ["Id"] = port.Id,
                ["Alias"] = port.Id,
                ["Kind"] = "Port",
                ["MachineId"] = machineId,
                ["ZoneId"] = "ZONE-A",
                ["Custom"] = new JsonObject(),
                ["PositionX"] = port.X,
                ["PositionY"] = port.Y,
                ["PositionZ"] = 0,
                ["AcceptableCarrierType"] = new JsonArray(JsonValue.Create("Any"))
            }).ToArray());
    }

    private static JsonArray CreateMachineConfig(MachineSettings settings)
    {
        return new JsonArray(
            new JsonObject
            {
                ["Id"] = settings.Id,
                ["AreaName"] = "Area1",
                ["BayName"] = "Bay-01",
                ["ShopName"] = "Transport",
                ["MaxCommandRetryCount"] = 10
            });
    }

    private static JsonArray CreateMachineStk3ds(MachineSettings settings)
    {
        return new JsonArray(
            new JsonObject
            {
                ["Id"] = settings.Id,
                ["TotalCapacity"] = 1000,
                ["AvailableCapacity"] = 1000
            });
    }



    private static JsonArray CreateUnitPorts(IReadOnlyList<Port> ports, string machineId)
    {
        return new JsonArray(
            ports.Select(p => (JsonNode)new JsonObject
            {
                ["Id"] = p.Id,
                ["MachineId"] = machineId,
                ["Kind"] = p.Kind,
                ["Custom"] = new JsonObject()
            }).ToArray());
    }

    private static JsonArray CreateNodes(IReadOnlyList<Port> ports, string machineId)
    {
        return new JsonArray(
            ports.Select(p => (JsonNode)new JsonObject
            {
                ["UnitPhysicalId"] = p.Id,
                ["MachineId"] = machineId,
                ["Kind"] = p.Kind,
                ["X"] = p.X,
                ["Y"] = p.Y,
                ["Z"] = 0
            }).ToArray());
    }

    private static JsonArray CreateZone(int portCount, string machineId)
    {
        return new JsonArray(
            new JsonObject
            {
                ["Id"] = "ZONE-A",
                ["MachineId"] = machineId,
                ["MaxCapacity"] = portCount,
                ["AvailableCapacity"] = portCount,
                ["StoredType"] = "None",
                ["Type"] = "Buffer",
                ["Priority"] = 30
            });
    }

    private static JsonArray CreatePool(PoolSettings poolSettings)
    {
        return new JsonArray(
            new JsonObject
            {
                ["Id"] = poolSettings.Id,
                ["Name"] = poolSettings.Name,
                ["MachineKind"] = poolSettings.MachineKind
            });
    }

    private static JsonArray CreatePoolMembers(IReadOnlyList<Port> ports, string machineId, PoolSettings poolSettings)
    {
        return new JsonArray(
            ports.Select(p => (JsonNode)new JsonObject
            {
                ["PoolId"] = poolSettings.Id,
                //["MemberType"] = "UNIT",
                //["MemberId"] = p.Id,
                ["UnitId"] = p.Id,
                ["MachineId"] = machineId
            }).ToArray());
    }

    private static JsonArray CreateTransportDomains(TransportDomainSettings transportDomainSettings)
    {
        return new JsonArray(
            new JsonObject
            {
                ["Id"] = transportDomainSettings.Id,
                ["Name"] = transportDomainSettings.Name,
                ["MachineKind"] = transportDomainSettings.MachineKind,
                ["AllowedCarrierTypes"] = new JsonArray{ JsonValue.Create("Pallet") }
            });
    }

    private static JsonArray CreateTransportDomainMembers(IReadOnlyList<Port> ports, string machineId, TransportDomainSettings transportDomainSettings)
    {
        return new JsonArray(
            ports.Select(port => (JsonNode)new JsonObject
            {
                ["TransportDomainId"] = transportDomainSettings.Id,
                ["MachineId"] = machineId,
                ["UnitId"] = port.Id
            }).ToArray());
    }

    private static JsonArray CreateSegments(IReadOnlyList<Port> ports, string machineId)
    {
        var result = new JsonArray();
        var segmentId = 1;

        foreach (var start in ports)
        {
            foreach (var end in ports.Where(p => p.Id != start.Id))
            {
                var dx = (double)end.X - start.X;
                var dy = (double)end.Y - start.Y;

                var distance = Math.Sqrt((dx * dx) + (dy * dy));

                result.Add(new JsonObject
                {
                    ["Id"] = $"seg{segmentId++}",
                    ["StartNodeId"] = start.Id,
                    ["EndNodeId"] = end.Id,
                    ["MachineId"] = machineId,
                    ["Cost"] = Math.Round(distance) //2000
                });
            }
        }

        return result;
    }

    private sealed record Port(string Id, string Kind, string SourceNodeId, int X, int Y);
    //{
    //    public int Number => int.Parse(Id[1..]);
    //}

    private static string SerializeMap(JsonObject output)
    {
        var compactFields = new HashSet<string>
        {
            "unitPort",
            "poolMember",
            "node",
            "segment"
        };

        var sb = new StringBuilder();
        sb.AppendLine("{");

        var properties = output.ToList();

        for (var i = 0; i < properties.Count; i++)
        {
            var property = properties[i];
            var key = property.Key;
            var value = property.Value;

            sb.Append("  ")
              .Append(JsonSerializer.Serialize(key))
              .Append(": ");

            if (compactFields.Contains(key) && value is JsonArray array)
            {
                sb.AppendLine("[");

                for (var j = 0; j < array.Count; j++)
                {
                    var item = array[j] as JsonObject
                        ?? throw new InvalidDataException($"{key} 배열 항목은 object여야 합니다.");

                    sb.Append("    ").Append(SerializeCompactObject(item));

                    if (j < array.Count - 1) sb.Append(',');

                    sb.AppendLine();
                }

                sb.Append("  ]");
            }
            else
            {
                var formatted = value?.ToJsonString(new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                }) ?? "null";

                var lines = formatted.Split(Environment.NewLine);

                sb.Append(lines[0]);

                for (var lineIndex = 1; lineIndex < lines.Length; lineIndex++)
                {
                    sb.AppendLine();
                    sb.Append("  ");
                    sb.Append(lines[lineIndex]);
                }
            }

            if (i < properties.Count - 1) sb.Append(',');

            sb.AppendLine();
        }

        sb.AppendLine("}");
        return sb.ToString();
    }

    //private static string SerializeCompactObject(JsonObject value)
    //{
    //    var properties = value.Select(property =>
    //    {
    //        var serializedValue = property.Value?.ToJsonString(
    //            new JsonSerializerOptions { 
    //                WriteIndented = false,
    //                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    //            }) ?? "null";

    //        return $"{JsonSerializer.Serialize(property.Key)}: {serializedValue}";
    //    });

    //    return $"{{ {string.Join(", ", properties)} }}";
    //}
    private static string SerializeCompactObject(JsonObject value)
    {
        var properties = value.Select(property =>
        {
            var serializedValue = property.Value?.ToJsonString(
                new JsonSerializerOptions
                {
                    WriteIndented = false,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder
                        .UnsafeRelaxedJsonEscaping
                }) ?? "null";

            return $"{JsonSerializer.Serialize(
                property.Key,
                new JsonSerializerOptions
                {
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder
                        .UnsafeRelaxedJsonEscaping
                })}: {serializedValue}";
        });

        return $"{{ {string.Join(", ", properties)} }}";
    }

    private static JsonArray CreateMachines(MachineSettings settings)
    {
        return new JsonArray
    {
        new JsonObject
        {
            ["Id"] = settings.Id,
            ["Model"] = settings.Model,
            ["Kind"] = settings.Kind,
            ["Alias"] = settings.Alias,
            ["ControllerName"] = settings.ControllerName,
            ["Vendor"] = settings.Vendor,
            ["DriverType"] = settings.DriverType,
            ["Disabled"] = settings.Disabled,
            ["Inactive"] = settings.Inactive,
            ["SyncRequired"] = settings.SyncRequired
        }
    };
    }
}
