using Bunit;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniWorkflowDesignerTests : TestContextBase
{
    private sealed class Step
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public async Task InspectorChanged_SemUpdateNode_PublicaPayloadEditadoEmNovoSnapshot()
    {
        var original = new Step { Name = "Antes" };
        var edited = new Step { Name = "Depois" };
        IReadOnlyList<DiagramNode>? published = null;
        var node = new DiagramNode { Id = "start", Data = original };
        var view = Render<OmniWorkflowDesigner<Step>>(p => p.Add(x => x.Nodes, new[] { node })
            .Add(x => x.Selection, new DiagramSelection(["start"]))
            .Add(x => x.NodesChanged, nodes => published = nodes));
        await view.InvokeAsync(() => view.FindComponent<OmniPropertyGrid<Step>>().Instance.PropertyChanged.InvokeAsync(new(edited, new Microsoft.AspNetCore.Components.Forms.FieldIdentifier(edited, nameof(Step.Name)), true)));
        Assert.NotNull(published);
        Assert.Same(edited, published[0].Data);
        Assert.Same(original, node.Data);
    }

    [Fact]
    public async Task Selection_RenderDoPai_PreservaSelecaoAteParametroMudar()
    {
        DiagramNode node = new() { Id = "start", Data = new Step { Name = "Start" } };
        var view = Render<OmniWorkflowDesigner<Step>>(p => p.Add(x => x.Nodes, new[] { node }));
        await view.InvokeAsync(() => view.FindComponent<OmniDiagramCanvas>().Instance.SelectionChanged.InvokeAsync(new DiagramSelection(["start"])));
        Assert.Single(view.FindComponents<OmniPropertyGrid<Step>>());

        view.Render(p => p.Add(x => x.Class, "parent-updated"));
        Assert.Single(view.FindComponents<OmniPropertyGrid<Step>>());

        view.Render(p => p.Add(x => x.Selection, new DiagramSelection(["start"])));
        view.Render(p => p.Add(x => x.Selection, DiagramSelection.Empty));
        Assert.Empty(view.FindComponents<OmniPropertyGrid<Step>>());
    }

    [Fact]
    public async Task InspectorChanged_DocumentoSubstituido_IgnoraEventoDoInspectorAnterior()
    {
        var oldModel = new Step { Name = "Anterior" };
        var restoredModel = new Step { Name = "Restaurado" };
        var notifications = 0;
        var view = Render<OmniWorkflowDesigner<Step>>(p => p
            .Add(x => x.Nodes, new[] { new DiagramNode { Id = "start", Data = oldModel } })
            .Add(x => x.Selection, new DiagramSelection(["start"]))
            .Add(x => x.NodesChanged, _ => notifications++));
        var oldCallback = view.FindComponent<OmniPropertyGrid<Step>>().Instance.PropertyChanged;

        view.Render(p => p.Add(x => x.Nodes, new[] { new DiagramNode { Id = "start", Data = restoredModel } }));
        await view.InvokeAsync(() => oldCallback.InvokeAsync(new(oldModel,
            new Microsoft.AspNetCore.Components.Forms.FieldIdentifier(oldModel, nameof(Step.Name)), true)));

        Assert.Equal(0, notifications);
        Assert.Same(restoredModel, view.FindComponent<OmniPropertyGrid<Step>>().Instance.Model);
    }

    [Fact]
    public void Renders_typed_inspector_validation_and_cross_cutting_attributes()
    {
        DiagramNode node = new() { Id = "start", Title = "Start", Data = new Step { Name = "Start" } };
        DataFormSchema<Step> inspector = DataFormSchema<Step>.Create(form => form.Field(step => step.Name));

        var cut = Render<OmniWorkflowDesigner<Step>>(parameters => parameters
            .Add(component => component.Nodes, new[] { node })
            .Add(component => component.Selection, new DiagramSelection(["start"]))
            .Add(component => component.InspectorSchema, inspector)
            .Add(component => component.Validator, static (_, _) => ["Missing terminal step."])
            .Add(component => component.Class, "custom-workflow")
            .Add(component => component.Style, "min-height:600px")
            .AddUnmatched("data-testid", "workflow"));

        Assert.Contains("custom-workflow", cut.Find(".omni-workflow-designer").ClassName);
        Assert.Equal("workflow", cut.Find(".omni-workflow-designer").GetAttribute("data-testid"));
        Assert.Contains("Missing terminal step.", cut.Find("[role=alert]").TextContent);
        Assert.NotNull(cut.Find(".omni-property-grid"));
    }

    [Fact]
    public async Task Move_undo_and_redo_publish_immutable_snapshots()
    {
        DiagramNode node = new() { Id = "start", Title = "Start", X = 10, Y = 20 };
        List<IReadOnlyList<DiagramNode>> snapshots = [];
        var cut = Render<OmniWorkflowDesigner<Step>>(parameters => parameters
            .Add(component => component.Nodes, new[] { node })
            .Add(component => component.NodesChanged, nodes => snapshots.Add(nodes)));
        OmniDiagramCanvas canvas = cut.FindComponent<OmniDiagramCanvas>().Instance;

        await cut.InvokeAsync(() => canvas.NodesMoved.InvokeAsync([new DiagramNodeMove("start", 100, 120)]));
        Assert.True(cut.Instance.CanUndo);
        Assert.Equal(100, snapshots[^1][0].X);

        await cut.InvokeAsync(cut.Instance.UndoAsync);
        Assert.True(cut.Instance.CanRedo);
        Assert.Equal(10, snapshots[^1][0].X);

        await cut.InvokeAsync(cut.Instance.RedoAsync);
        Assert.Equal(100, snapshots[^1][0].X);
    }

    [Fact]
    public void Rejects_unbounded_history_values()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Render<OmniWorkflowDesigner<Step>>(parameters => parameters
            .Add(component => component.MaximumHistory, 201)));
    }
}
