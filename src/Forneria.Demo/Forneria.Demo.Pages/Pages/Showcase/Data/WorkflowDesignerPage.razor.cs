using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class WorkflowDesignerPage
{

    private IReadOnlyList<DiagramNode> _nos =
    [
        new() { Id = "inicio", X = 60, Y = 120, Title = "Início", Icon = "play", OutPorts = [new("Próximo", DiagramPortKind.Success)], Data = new EtapaFluxo { Nome = "Início", Responsavel = "Sistema" } },
        new() { Id = "aprovar", X = 380, Y = 120, Title = "Aprovar pedido", Icon = "badge-check", OutPorts = [new("Aprovado", DiagramPortKind.Success), new("Rejeitado", DiagramPortKind.Failure)], Data = new EtapaFluxo { Nome = "Aprovar pedido", Responsavel = "Gestor" } }
    ];
    private IReadOnlyList<DiagramEdge> _arestas = [new("e1", "inicio", "Próximo", "aprovar")];

    private static readonly DataFormSchema<EtapaFluxo> InspectorSchema = DataFormSchema<EtapaFluxo>.Create(form => form
        .AutoGenerateFields(false)
        .Field(item => item.Nome, field => field.Label("Nome").Required())
        .Field(item => item.Responsavel, field => field.Label("Responsável")));

    private Task AtualizarNos(IReadOnlyList<DiagramNode> nos)
    {
        _nos = nos;
        return Task.CompletedTask;
    }

    private static IReadOnlyList<string> Validar(IReadOnlyList<DiagramNode> nos, IReadOnlyList<DiagramEdge> arestas)
        => nos.Count > 0 && arestas.Count == 0 ? ["Conecte as etapas do fluxo."] : [];

    private const string ExampleCode = """
<OmniWorkflowDesigner TNode="EtapaFluxo"
                      Nodes="@nos" NodesChanged="@AtualizarNos"
                      Edges="@arestas"
                      InspectorSchema="@InspectorSchema"
                      Validator="@Validar" />
""";

    [Microsoft.AspNetCore.Components.Inject]
    private Omni.Blazor.Services.FileDownloadService Downloads { get; set; } = default!;

    private async Task DownloadAsync()
    {
        using var stream = new MemoryStream(CaptureDocument());
        await Downloads.DownloadAsync("fluxo.json", stream, "application/json");
    }

    private byte[]? _savedDocument;
    private string _savedText = "";
    private DiagramViewport _viewport = DiagramViewport.Default;
    private byte[] CaptureDocument() => WorkflowDocuments.Serialize(
        WorkflowDocuments.Capture("showcase/orders/v1", _nos, _arestas, _viewport, (EtapaFluxo etapa) => etapa with { }),
        WorkflowDemoJsonContext.Default.WorkflowDocumentEtapaFluxo);
    private string CurrentDocumentText => System.Text.Encoding.UTF8.GetString(CaptureDocument());
    private void SaveDocument()
    {
        _savedDocument = CaptureDocument();
        _savedText = System.Text.Encoding.UTF8.GetString(_savedDocument);
    }
    private void RestoreDocument()
    {
        if (_savedDocument is null) return;
        var document = WorkflowDocuments.Deserialize(_savedDocument, "showcase/orders/v1", WorkflowDemoJsonContext.Default.WorkflowDocumentEtapaFluxo);
        _nos = WorkflowDocuments.RestoreNodes(document);
        _arestas = document.Edges;
        _viewport = document.Viewport;
    }
}
