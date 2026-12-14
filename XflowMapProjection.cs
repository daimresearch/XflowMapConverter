using System.Text.Json.Nodes;

namespace XflowMapConverter;

internal static class XflowMapProjection
{
    public static JsonObject Project(string mapName, IReadOnlyList<Port> ports, ConverterSettings settings)
    {
        var machineId = settings.Machine.Id;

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

            ["machine"] = CreateMachines(settings.Machine),
            ["machineConfig"] = CreateMachineConfig(settings.Machine),
            ["machineStk3ds"] = CreateMachineStk3ds(settings.Machine),
            ["physicalUnitGroup"] = new JsonArray(),
            ["unitEquivalence"] = new JsonArray(),
            ["zone"] = CreateZone(ports.Count, machineId),
            ["pool"] = CreatePools(settings.Pools),
            ["transportDomain"] = CreateTransportDomains(settings.TransportDomains),

            ["unit"] = CreateUnits(ports, machineId),
            ["unitPort"] = CreateUnitPorts(ports, machineId),
            ["poolMember"] = CreateMembers(ports, machineId, settings.Pools.Select(pool => (pool.Id, pool.UnitIds)), "Pool", "PoolId"),
            ["transportDomainMember"] = CreateMembers(ports, machineId, settings.TransportDomains.Select(domain => (domain.Id, domain.UnitIds)), "Transport Domain", "TransportDomainId"),
            ["node"] = CreateNodes(ports, machineId),
            ["segment"] = CreateSegments(ports, machineId)
        };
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

    private static JsonArray CreatePools(IReadOnlyList<PoolSettings> pools)
    {
        return new JsonArray(pools.Select(pool => (JsonNode)new JsonObject
        {
            ["Id"] = pool.Id,
            ["Name"] = pool.Name,
            ["MachineKind"] = pool.MachineKind
        }).ToArray());
    }

    private static JsonArray CreateMembers(
        IReadOnlyList<Port> ports, string machineId, IEnumerable<(int Id, List<string> UnitIds)> groups,
        string groupName, string idField)
    {
        var portIds = ports.Select(port => port.Id).ToHashSet(StringComparer.Ordinal);
        var groupIds = new HashSet<int>();
        var members = new JsonArray();

        foreach (var (id, configuredUnitIds) in groups)
        {
            if (!groupIds.Add(id))
                throw new InvalidDataException($"중복된 {groupName} Id가 있습니다. ({id})");

            var unitIds = configuredUnitIds.Count == 0
                ? ports.Select(port => port.Id)
                : configuredUnitIds.Distinct(StringComparer.Ordinal);

            foreach (var unitId in unitIds)
            {
                if (!portIds.Contains(unitId))
                    throw new InvalidDataException($"{groupName} {id}에 지정된 Unit Id를 입력 포트에서 찾을 수 없습니다. ({unitId})");

                members.Add(new JsonObject
                {
                    [idField] = id,
                    ["UnitId"] = unitId,
                    ["MachineId"] = machineId
                });
            }
        }

        return members;
    }

    private static JsonArray CreateTransportDomains(IReadOnlyList<TransportDomainSettings> domains)
    {
        return new JsonArray(domains.Select(domain => (JsonNode)new JsonObject
        {
            ["Id"] = domain.Id,
            ["Name"] = domain.Name,
            ["MachineKind"] = domain.MachineKind,
            ["AllowedCarrierTypes"] = new JsonArray(
                domain.AllowedCarrierTypes.Select(type => (JsonNode?)JsonValue.Create(type)).ToArray())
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
                    ["Cost"] = Math.Round(distance)
                });
            }
        }

        return result;
    }

    private static JsonArray CreateMachines(MachineSettings settings)
    {
        return new JsonArray(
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
            });
    }
}
