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

    private static readonly string[] Kinds = ["Início", "Condição", "Aprovação", "Decisão", "Processamento", "Notificação", "Temporizador", "Subfluxo", "Fim"];
    private bool _allowCycles;
    private string _feedback = "";
    private string _input = "";

    private void Drop(DiagramExternalDropEventArgs args) => Add(args.Payload, args.X, args.Y);

    private void Add(string kind, double x, double y)
    {
        if (!Kinds.Contains(kind) || !double.IsFinite(x) || !double.IsFinite(y) || _nos.Count >= 200) return;
        var node = new DiagramNode
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = kind,
            X = Math.Round(x / 20) * 20,
            Y = Math.Round(y / 20) * 20,
            HasInPort = kind != "Início",
            OutPorts = kind switch
            {
                "Fim" => [],
                "Decisão" or "Condição" or "Aprovação" => [new("Sim", DiagramPortKind.Success), new("Não", DiagramPortKind.Failure)],
                _ => [new("Próximo")]
            },
            Data = new EtapaFluxo { Nome = kind, Responsavel = "Equipe" }
        };
        _nos = [.. _nos, node];
        _feedback = $"Etapa adicionada · {kind}";
    }

    private void Connect(DiagramConnectEventArgs args)
    {
        if (!_nos.Any(n => n.Id == args.SourceId && n.OutPorts.Any(p => p.Name == args.SourcePort)) ||
            !_nos.Any(n => n.Id == args.TargetId && n.HasInPort) || args.TargetPort != "In" ||
            _arestas.Any(e => e.Source == args.SourceId && e.SourcePort == args.SourcePort))
        {
            _feedback = "Porta indisponível.";
            return;
        }
        DiagramEdge edge = new(Guid.NewGuid().ToString("N"), args.SourceId, args.SourcePort, args.TargetId);
        DiagramEdge[] next = [.. _arestas, edge];
        if (!_allowCycles && !WorkflowGraph.TryOrder(_nos, next, out _))
        {
            _feedback = "A conexão criaria um ciclo.";
            return;
        }
        _arestas = next;
        _feedback = "Conexão criada.";
    }

    private void Arrange()
    {
        _nos = _nos.GroupBy(n => (n.Data as EtapaFluxo)?.Responsavel)
            .SelectMany((group, line) => group.Select((node, index) => node with
            {
                X = 40 + 280 * index,
                Y = 60 + 160 * line
            })).ToArray();
    }

    private void Simulate() => _feedback = WorkflowGraph.TryOrder(_nos, _arestas, out var order)
        ? "Ordem simulada · " + string.Join(" → ", order.Select(n => n.Title))
        : "A simulação requer um fluxo sem ciclos.";

    private void Import()
    {
        _feedback = "Documento inválido.";
        if (_input.Length > 65536) return;
        try
        {
            var doc = WorkflowDocuments.Deserialize(System.Text.Encoding.UTF8.GetBytes(_input),
                "showcase/orders/v1", WorkflowDemoJsonContext.Default.WorkflowDocumentEtapaFluxo);
            var nodes = WorkflowDocuments.RestoreNodes(doc);
            if (nodes.Count > 200 || (!_allowCycles && !WorkflowGraph.TryOrder(nodes, doc.Edges, out _))) return;
            (_nos, _arestas, _viewport) = (nodes, doc.Edges, doc.Viewport);
            _feedback = "Documento importado.";
        }
        catch (Exception e) when (e is ArgumentException or System.Text.Json.JsonException or InvalidOperationException or InvalidDataException) { }
    }

    private IReadOnlyList<string> Validar(IReadOnlyList<DiagramNode> nos, IReadOnlyList<DiagramEdge> arestas)
        => !_allowCycles && !WorkflowGraph.TryOrder(nos, arestas, out _) ? ["Revise os ciclos do fluxo."] :
            nos.Count > 0 && arestas.Count == 0 ? ["Conecte as etapas do fluxo."] : [];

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
