using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

/// <summary>Bounded, version-aware workflow persistence with caller-supplied JSON metadata for AOT.</summary>
public static class WorkflowDocuments
{
    /// <summary>Captures detached visual collections and payloads using the application's explicit clone function.</summary>
    public static WorkflowDocument<TPayload> Capture<TPayload>(string schemaId, IReadOnlyList<DiagramNode> nodes,
        IReadOnlyList<DiagramEdge> edges, DiagramViewport viewport, Func<TPayload, TPayload> clonePayload) where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(nodes);
        ArgumentNullException.ThrowIfNull(edges);
        ArgumentNullException.ThrowIfNull(clonePayload);
        if (nodes.Count > 2000 || edges.Count > 10000) throw new ArgumentException("Workflow exceeds document limits.");
        var copied = nodes.Select(node => new WorkflowDocumentNode<TPayload>(
            node with { Data = null, OutPorts = Array.AsReadOnly(node.OutPorts.ToArray()) },
            node.Data is null ? null : node.Data is TPayload payload ? clonePayload(payload) : throw new ArgumentException("Node payload does not match the document type."))).ToArray();
        var document = new WorkflowDocument<TPayload>(schemaId, Array.AsReadOnly(copied), Array.AsReadOnly(edges.ToArray()), viewport);
        Validate(document, schemaId);
        return document;
    }

    /// <summary>Serializes a validated document; maximum UTF-8 length defaults to 2 MiB.</summary>
    public static byte[] Serialize<TPayload>(WorkflowDocument<TPayload> document, JsonTypeInfo<WorkflowDocument<TPayload>> jsonTypeInfo,
        int maxBytes = 2 * 1024 * 1024) where TPayload : class
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        ArgumentNullException.ThrowIfNull(document);
        Validate(document, document.SchemaId);
        using var stream = new BoundedMemoryStream(maxBytes);
        JsonSerializer.Serialize(stream, document, jsonTypeInfo);
        return stream.ToArray();
    }

    /// <summary>Rejects oversized, unknown-version, wrong-schema and structurally invalid documents before applying them.</summary>
    public static WorkflowDocument<TPayload> Deserialize<TPayload>(ReadOnlySpan<byte> json, string expectedSchemaId,
        JsonTypeInfo<WorkflowDocument<TPayload>> jsonTypeInfo, int maxBytes = 2 * 1024 * 1024) where TPayload : class
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        ArgumentNullException.ThrowIfNull(jsonTypeInfo);
        if (json.Length > maxBytes) throw new ArgumentException("Workflow exceeds the serialized size limit.", nameof(json));
        var document = JsonSerializer.Deserialize(json, jsonTypeInfo) ?? throw new JsonException("Workflow document cannot be null.");
        Validate(document, expectedSchemaId);
        return document;
    }

    /// <summary>Materializes a fresh node list for the controlled WorkflowDesigner.Nodes parameter.</summary>
    public static IReadOnlyList<DiagramNode> RestoreNodes<TPayload>(WorkflowDocument<TPayload> document) where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(document);
        Validate(document, document.SchemaId);
        return Array.AsReadOnly(document.Nodes.Select(node => node.Visual with { Data = node.Payload, OutPorts = Array.AsReadOnly(node.Visual.OutPorts.ToArray()) }).ToArray());
    }

    /// <summary>Validates version 1, schema identity, finite geometry, unique identities and existing connected ports.</summary>
    public static void Validate<TPayload>(WorkflowDocument<TPayload> document, string expectedSchemaId) where TPayload : class
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedSchemaId);
        if (document.Version != 1 || !string.Equals(document.SchemaId, expectedSchemaId, StringComparison.Ordinal))
            throw new ArgumentException("Unsupported workflow version or schema.", nameof(document));
        if (document.Nodes is null || document.Edges is null || document.Viewport is null || document.Nodes.Count > 2000 || document.Edges.Count > 10000
            || !double.IsFinite(document.Viewport.X) || !double.IsFinite(document.Viewport.Y) || !double.IsFinite(document.Viewport.Zoom) || document.Viewport.Zoom <= 0)
            throw new ArgumentException("Invalid workflow collections or viewport.", nameof(document));
        var nodes = new Dictionary<string, DiagramNode>(StringComparer.Ordinal);
        foreach (var item in document.Nodes)
        {
            var node = item?.Visual;
            if (node is null || string.IsNullOrWhiteSpace(node.Id) || node.Data is not null || !double.IsFinite(node.X) || !double.IsFinite(node.Y)
                || node.OutPorts is null || node.OutPorts.Count > 256 || node.OutPorts.Any(port => port is null || string.IsNullOrWhiteSpace(port.Name))
                || node.OutPorts.Select(port => port.Name).Distinct(StringComparer.Ordinal).Count() != node.OutPorts.Count || !nodes.TryAdd(node.Id, node))
                throw new ArgumentException("Invalid or duplicate workflow node.", nameof(document));
        }
        var edgeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var edge in document.Edges)
        {
            if (edge is null || string.IsNullOrWhiteSpace(edge.Id) || !edgeIds.Add(edge.Id)
                || edge.Source is null || edge.Target is null || !nodes.TryGetValue(edge.Source, out var source) || !nodes.TryGetValue(edge.Target, out var target)
                || !target.HasInPort || edge.TargetPort != "In" || !source.OutPorts.Any(port => port.Name == edge.SourcePort))
                throw new ArgumentException("Invalid workflow edge or missing port.", nameof(document));
        }
    }
}
