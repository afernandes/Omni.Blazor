using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDataGridFormEditor<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem>
    where TItem : class
{
    // The form owns validation updates and the CRUD coordinator owns saving state.
    private EventCallback<MouseEventArgs> SubmitClick =>
        new(NonRenderingEventReceiver.Instance, (Func<Task>)SubmitAsync);

    private ValidationMessageStore? _serverErrors;
    private bool _focusServerError;

    internal string[]? ShowServerErrors(TItem draft, IReadOnlyDictionary<string, string[]> errors)
    {
        if (_form is null || _subscribedContext is not { } context
            || !ReferenceEquals(context.Model, draft) || !ReferenceEquals(_form.CurrentEditContext, context))
            return null;

        ClearServerErrors();
        var remaining = new Dictionary<string, string[]>(errors, StringComparer.OrdinalIgnoreCase);
        foreach (var (path, field) in _form.VisibleValidationFields())
        {
            if (!remaining.Remove(path, out var messages)) continue;
            _serverErrors ??= new ValidationMessageStore(context);
            _serverErrors.Add(field, messages);
        }
        if (_serverErrors is null) return null;
        _focusServerError = _form.FocusFirstInvalidOnSubmit;
        context.NotifyValidationStateChanged();
        return remaining.Values.SelectMany(static values => values).ToArray();
    }

    private void ClearServerErrors()
    {
        _focusServerError = false;
        _serverErrors?.Clear();
        _serverErrors = null;
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs args)
        => ClearServerErrors();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_focusServerError || Saving || Disabled || _form is null) return;
        _focusServerError = false;
        await _form.FocusFirstInvalidAsync();
    }

    protected override void OnAfterRender(bool firstRender)
    {
        EditContext? context = _form?.CurrentEditContext;
        if (ReferenceEquals(context, _subscribedContext)) return;
        DetachContext();
        _subscribedContext = context;
        if (context is null) return;
        context.OnFieldChanged += OnFieldChanged;
        context.OnValidationRequested += OnValidationRequested;
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs args)
    {
        if (_form?.IsExplicitFieldValidation(args.FieldIdentifier) == true) return;
        if (_serverErrors?[args.FieldIdentifier].Any() == true)
        {
            _serverErrors.Clear(args.FieldIdentifier);
            _subscribedContext?.NotifyValidationStateChanged();
        }
        ObserveTask(DirtyChanged.InvokeAsync(IsModified), "OmniDataGridFormEditor.DirtyChanged");
    }

    private void DetachContext()
    {
        if (_subscribedContext is not { } context) return;
        _subscribedContext = null;
        context.OnFieldChanged -= OnFieldChanged;
        context.OnValidationRequested -= OnValidationRequested;
        ClearServerErrors();
    }

    /// <summary>Releases the EditContext event subscription.</summary>
    public void Dispose()
    {
        DetachContext();
        GC.SuppressFinalize(this);
    }
}
