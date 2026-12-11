using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class SchedulerFormPage
{
    private bool _interactiveReady;
    private readonly List<CompromissoAgenda> _compromissos =
    [
        new() { Id = 1, Titulo = "Planejamento do produto", Inicio = DateTime.Today.AddHours(9), Fim = DateTime.Today.AddHours(10) },
        new() { Id = 2, Titulo = "Revisão de acessibilidade", Inicio = DateTime.Today.AddHours(14), Fim = DateTime.Today.AddHours(15) }
    ];

    private static readonly SchedulerSchema<CompromissoAgenda> SchedulerSchema = SchedulerSchema<CompromissoAgenda>.Create(scheduler => scheduler
        .Range(item => item.Inicio, item => item.Fim)
        .Text(item => item.Titulo)
        .Height("540px"));

    private static readonly DataFormSchema<CompromissoAgenda> FormSchema = DataFormSchema<CompromissoAgenda>.Create(form => form
        .AutoGenerateFields(false)
        .Field(item => item.Titulo, field => field.Label("Título").Required())
        .Field(item => item.Inicio, field => field.Label("Início"))
        .Field(item => item.Fim, field => field.Label("Fim"))
        .Field(item => item.Recorrencia, field => field.Label("Recorrência da série").Template(RecurrenceTemplate)));

    private static readonly EntityEditorSchema<CompromissoAgenda, int> EditorSchema = EntityEditorSchema<CompromissoAgenda, int>.Create(editor => editor
        .Key(item => item.Id)
        .Form(FormSchema)
        .Create(() => new CompromissoAgenda { Id = Random.Shared.Next(100, 10_000), Inicio = DateTime.Today.AddHours(8), Fim = DateTime.Today.AddHours(9) }, "Novo compromisso")
        .Edit(item => item with { }, item => $"Editar {item.Titulo}")
        .Delete(item => $"Remover o compromisso {item.Titulo}?"));

    private const string ExampleCode = """
<OmniSchedulerForm TItem="CompromissoAgenda" TKey="int"
                   Items="@compromissos"
                   SchedulerSchema="@SchedulerSchema"
                   EditorSchema="@EditorSchema" />
""";

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;
        _interactiveReady = true;
        StateHasChanged();
    }

    private static RenderFragment RecurrenceTemplate(DataFormFieldContext<CompromissoAgenda, RecurrenceRule> context) => builder =>
    {
        builder.OpenComponent<OmniRecurrenceEditor>(0);
        builder.AddAttribute(1, nameof(OmniRecurrenceEditor.Value), context.Value);
        builder.AddAttribute(2, nameof(OmniRecurrenceEditor.ValueChanged), context.ValueChanged);
        builder.AddAttribute(3, nameof(OmniRecurrenceEditor.ValueExpression), context.ValueExpression);
        builder.CloseComponent();
    };
}
