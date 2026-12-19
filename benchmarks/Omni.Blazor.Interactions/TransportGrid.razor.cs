using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

public partial class TransportGrid
{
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
    private string _edited = "";
    private int _accepted;
    private bool _visible = true;

    private async Task ReconcileAsync(Guid id)
    {
        var row = await Provider.ReceiptAsync(id, _lifetime.Token);
        if (row is not null && _grid is not null)
            await _grid.ResolveMutationAsync(id, true, row);
    }

    private async Task ValidateAsync(EditContext context, ValidationMessageStore messages, CancellationToken token)
    {
        if (!await Provider.ValidateAsync(_model.Name, token))
            messages.Add(context.Field(nameof(RecoveryRow.Name)), "Nome indisponível");
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
