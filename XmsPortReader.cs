using System.Text.Json.Nodes;

namespace XflowMapConverter;

internal sealed record Port(string Id, string Kind, int X, int Y);

internal static class XmsPortReader
{
    public static IReadOnlyList<Port> Read(JsonObject source)
    {
        var sourceNodes = source["nodes"] as JsonArray
            ?? throw new InvalidDataException("입력 JSON에 nodes 배열이 없습니다.");
        var sourcePorts = source["ports"] as JsonArray
            ?? throw new InvalidDataException("입력 JSON에 ports 배열이 없습니다.");
        var nodesById = sourceNodes.ToDictionary(
            node => node!["id"]!.GetValue<string>(),
            node => node!.AsObject());

        var ports = sourcePorts
            .Select(portNode =>
            {
                var port = portNode!.AsObject();

                var kind = port["kind"]?.GetValue<string>() ?? throw new InvalidDataException("포트 kind가 없습니다.");

                if (kind is not ("Buffer" or "Station"))
                {
                    throw new InvalidDataException($"지원하지 않는 포트 kind: {kind}");
                }

                var sourceId = port["id"]!.GetValue<string>();
                var sourceNodeId = port["nodeId"]!.GetValue<string>();

                if (!nodesById.TryGetValue(sourceNodeId, out var sourceNode))
                {
                    throw new InvalidDataException($"포트 {sourceId}에 연결된 node {sourceNodeId}를 찾을 수 없습니다.");
                }

                return new Port(
                    sourceId,
                    kind,
                    (int)Math.Round(sourceNode["x"]!.GetValue<double>()),
                    (int)Math.Round(sourceNode["y"]!.GetValue<double>()));
            })
            .OrderBy(port => port.Kind == "Buffer" ? 0 : 1)
            .ThenBy(port => port.Id)
            .ToList();

        if (ports.Select(port => port.Id).Distinct(StringComparer.Ordinal).Count() != ports.Count)
            throw new InvalidDataException("입력 JSON에 중복된 포트 Id가 있습니다.");

        return ports;
    }
}
