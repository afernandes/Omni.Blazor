using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Validates graph references and produces a deterministic dependency order without executing node payloads.</summary>
public static class WorkflowGraph
{
    public static bool TryOrder(IReadOnlyList<DiagramNode> nodes, IReadOnlyList<DiagramEdge> edges,
        out IReadOnlyList<DiagramNode> order)
    {
        order = [];
        var byId = new Dictionary<string, DiagramNode>(StringComparer.Ordinal);
        foreach (var node in nodes)
            if (string.IsNullOrWhiteSpace(node.Id) || !byId.TryAdd(node.Id, node)) return false;
        var degrees = byId.Keys.ToDictionary(id => id, _ => 0);
        var links = byId.Keys.ToDictionary(id => id, _ => new List<string>());
        foreach (var edge in edges)
        {
            if (!links.TryGetValue(edge.Source, out var targets) || !degrees.ContainsKey(edge.Target)) return false;
            targets.Add(edge.Target);
            degrees[edge.Target]++;
        }
        var queue = new Queue<DiagramNode>(nodes.Where(n => degrees[n.Id] == 0));
        List<DiagramNode> result = [];
        while (queue.TryDequeue(out var node))
        {
            result.Add(node);
            foreach (var target in links[node.Id])
                if (--degrees[target] == 0) queue.Enqueue(byId[target]);
        }
        if (result.Count != nodes.Count) return false;
        order = result.AsReadOnly();
        return true;
    }
}
