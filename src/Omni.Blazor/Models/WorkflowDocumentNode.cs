namespace Omni.Blazor.Models;

/// <summary>Persistable visual node plus explicitly typed payload. Visual.Data must remain null.</summary>
public sealed record WorkflowDocumentNode<TPayload>(DiagramNode Visual, TPayload? Payload) where TPayload : class;
