using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Tests.Utilities;

public sealed class WorkflowDocumentsTests
{
    private static WorkflowDocument<WorkflowTestPayload> Create() => WorkflowDocuments.Capture("orders/v1",
        [new DiagramNode { Id = "start", Title = "Start", OutPorts = [new("Next")], Data = new WorkflowTestPayload("Entrada") }, new DiagramNode { Id = "end", Title = "End" }],
        [new("edge", "start", "Next", "end")], DiagramViewport.Default, (WorkflowTestPayload payload) => payload with { });

    [Fact]
    public void Serialize_DocumentoTipado_RestauraPayloadPortasEViewport()
    {
        var original = Create();
        var bytes = WorkflowDocuments.Serialize(original, WorkflowTestJsonContext.Default.WorkflowDocumentWorkflowTestPayload);
        var restored = WorkflowDocuments.Deserialize(bytes, "orders/v1", WorkflowTestJsonContext.Default.WorkflowDocumentWorkflowTestPayload);
        var nodes = WorkflowDocuments.RestoreNodes(restored);
        Assert.Equal(1, restored.Version);
        Assert.Equal(original.Viewport, restored.Viewport);
        Assert.Equal("Next", nodes[0].OutPorts[0].Name);
        Assert.Equal("Entrada", Assert.IsType<WorkflowTestPayload>(nodes[0].Data).Nome);
        Assert.Null(original.Nodes[0].Visual.Data);
        Assert.Equal(original.Edges, restored.Edges);
    }

    [Fact]
    public void Validate_VersaoSchemaOuConexaoInvalida_RejeitaAntesDeAplicar()
    {
        var document = Create();
        Assert.Throws<ArgumentException>(() => WorkflowDocuments.Validate(document with { Version = 99 }, "orders/v1"));
        Assert.Throws<ArgumentException>(() => WorkflowDocuments.Validate(document, "another/v1"));
        Assert.Throws<ArgumentException>(() => WorkflowDocuments.Validate(document with { Edges = [new("e", "start", "Missing", "end")] }, "orders/v1"));
        Assert.Throws<ArgumentException>(() => WorkflowDocuments.Validate(document with { Nodes = [document.Nodes[0], document.Nodes[0]] }, "orders/v1"));
    }

    [Fact]
    public void Serialize_LimiteDeBytes_InterrompeEscrita()
    {
        Assert.Throws<IOException>(() => WorkflowDocuments.Serialize(Create(), WorkflowTestJsonContext.Default.WorkflowDocumentWorkflowTestPayload, 16));
        Assert.Throws<ArgumentException>(() => WorkflowDocuments.Deserialize(new byte[17], "orders/v1", WorkflowTestJsonContext.Default.WorkflowDocumentWorkflowTestPayload, 16));
    }
}
