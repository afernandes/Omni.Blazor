using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

public partial class RecoveryGrid
{
    [Inject] private RecoveryTrial Trial { get; set; } = default!;

    internal Omni.Blazor.Components.OmniDataGridForm<RecoveryRow, int>? Grid { get; set; }
    private int _renders;
    private void Ping() => _renders++;
    private readonly List<RecoveryRow> _items = [new() { Id = 1, Name = "Ana" }];
    private static readonly DataGridFormSchema<RecoveryRow, int> Schema =
        DataGridFormSchema<RecoveryRow, int>.Create(crud => crud
            .Key(row => row.Id)
            .Form(DataFormSchema<RecoveryRow>.Create(form => form.AutoGenerateFields(false).Field(row => row.Name)))
            .Grid(grid => grid.AutoColumnsFromForm(false).Column(row => row.Name))
            .Edit(edit => edit.Clone(row => row.Copy())));
}
