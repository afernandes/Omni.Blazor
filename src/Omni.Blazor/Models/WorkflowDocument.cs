namespace Omni.Blazor.Models;

/// <summary>Versioned workflow design document. It describes a graph and never executes it.</summary>
public sealed record WorkflowDocument<TPayload>(
    string SchemaId,
    IReadOnlyList<WorkflowDocumentNode<TPayload>> Nodes,
    IReadOnlyList<DiagramEdge> Edges,
    DiagramViewport Viewport,
    int Version = 1) where TPayload : class;
