using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class DialogDispatchEditor
{
    private static readonly string[] Locations = ["Centro"];
    private static readonly string[] Methods = ["Retirada", "Entrega local"];
    private readonly string _prefix = $"dispatch-{Guid.NewGuid():N}";
    private string ReferenceId => _prefix + "-reference";
    private string DateId => _prefix + "-date";
    private string NoteId => _prefix + "-note";
    private string? _reference;
    private string? _method = Methods[0];
    private DateOnly? _date;
    private string? _note;

    [Inject] private DialogService Dialog { get; set; } = default!;

    private void Cancel(MouseEventArgs _) => Dialog.Close();

    private void Confirm(MouseEventArgs _) =>
        Dialog.Close(string.Join(" · ", new[] { _reference, _method, _date?.ToString("dd/MM/yyyy"), _note }
            .Where(value => !string.IsNullOrWhiteSpace(value))));
}
