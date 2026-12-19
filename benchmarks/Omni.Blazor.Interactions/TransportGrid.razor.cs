using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

public partial class TransportGrid
{
    [Inject] private HttpTrial Trial { get; set; } = default!;
    [Inject] private TrialProvider Provider { get; set; } = default!;
    private static readonly DataFormSchema<RecoveryRow> Fields =
        DataFormSchema<RecoveryRow>.Create(form => form.AutoGenerateFields(false).Field(row => row.Name));
    private static readonly DataGridFormSchema<RecoveryRow, int> Schema =
        DataGridFormSchema<RecoveryRow, int>.Create(crud => crud.Key(row => row.Id).Form(Fields)
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(row => row.Name))
            .Edit(edit => edit.Clone(row => row.Copy())));

    private readonly CancellationTokenSource _lifetime = new();
    private readonly RecoveryRow _model = new();
    private OmniDataGridForm<RecoveryRow, int>? _grid;
    private OmniDataForm<RecoveryRow>? _form;
    private string _completed = "";
    private string _edited = "";
    private int _accepted;
    private bool _visible = true;

    private async Task ReconcileAsync(Guid id)
    {
        var row = await Provider.ReceiptAsync(id, _lifetime.Token);
        if (row is not null && _grid is not null)
            await _grid.ResolveMutationAsync(id, true, row);
    }

    private async Task CheckAsync()
    {
        if (!_visible || _form is null) return;
        var name = _model.Name;
        bool valid = await _form.ValidateAsync(_lifetime.Token);
        _completed = $"{name}={valid}";
    }

    private async Task ValidateAsync(EditContext context, ValidationMessageStore messages, CancellationToken token)
    {
        var name = _model.Name;
        var field = context.Field(nameof(RecoveryRow.Name));
        try
        {
            // Simulate a provider that ignores supersession but still respects disposal.
            if (!await Provider.ValidateAsync(name, name == "slow" ? _lifetime.Token : token))
                messages.Add(field, "Nome indisponível");
        }
        catch (HttpRequestException exception) when (exception.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
        {
            messages.Add(field, "Serviço indisponível");
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
