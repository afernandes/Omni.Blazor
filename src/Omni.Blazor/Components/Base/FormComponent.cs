using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Components;

/// <summary>
/// Base class for form-bound inputs. Mirrors the contract of
/// <see cref="InputBase{TValue}"/> but on top of <see cref="OmniComponent"/>
/// so the Omni surface (Class/Style/Attributes) stays consistent.
///
/// <para>Integra com Blazor <see cref="EditContext"/>:</para>
/// <list type="bullet">
///   <item>Constrói um <see cref="FieldIdentifier"/> a partir de <see cref="ValueExpression"/>.</item>
///   <item>Chama <see cref="EditContext.NotifyFieldChanged"/> ao mutar valor → validators correm.</item>
///   <item>Escuta <c>OnValidationStateChanged</c> pra re-renderizar (toggle <c>omni-invalid</c>).</item>
/// </list>
///
/// <para>Validação per-input (estilo MudBlazor):</para>
/// <list type="bullet">
///   <item><see cref="Required"/> + <see cref="RequiredError"/> — checa não-default/não-empty.</item>
///   <item><see cref="Validation"/> — polymorphic, aceita várias formas de delegate / attribute.</item>
///   <item><see cref="OnlyValidateIfDirty"/> — silencia até o user mexer (evita red-on-load).</item>
/// </list>
///
/// <para>Validators irmãos (estilo Radzen):</para>
/// Inputs com <see cref="Name"/> definido registram-se no <see cref="OmniForm{TModel}"/>
/// pai para que componentes <c>OmniXxxValidator Component="Name"</c> consigam encontrá-los.
/// </summary>
public abstract class FormComponent<TValue> : OmniComponent, IOmniFormComponent, IDisposable
{
    private EditContext? _editContext;
    private ValidationMessageStore? _messageStore;
    private IOmniFormRegistry? _registeredForm;
    private string? _registeredName;
    private int _bindingRevision;
    private bool _isDirty;
    private bool _notifyingOwnFieldChange;
    private int _disposeState;
    private readonly object _validationSync = new();
    private CancellationTokenSource? _validationCts;
    private long _validationVersion;

    /// <summary>EditContext cascateado pelo <c>&lt;EditForm&gt;</c> / <c>OmniForm</c> mais próximo.</summary>
    [CascadingParameter]
    protected EditContext? EditContext
    {
        get => _editContext;
        set
        {
            if (_editContext == value) return;
            InvalidateBinding();
            DetachContext();
            _editContext = value;
            AttachContext();
        }
    }

    /// <summary>Form pai (cascade do <c>OmniForm</c>) — usado pra auto-registro
    /// pelo sistema de validators irmãos.</summary>
    [CascadingParameter] protected IOmniFormRegistry? FormRegistry { get; set; }

    /// <summary>Valor atual.</summary>
    [Parameter] public TValue? Value { get; set; }
    /// <summary>Notifica o consumidor quando o campo altera o valor.</summary>
    [Parameter] public EventCallback<TValue?> ValueChanged { get; set; }
    /// <summary>Expressão que identifica o campo no formulário e nas mensagens de validação.</summary>
    [Parameter] public Expression<Func<TValue?>>? ValueExpression { get; set; }

    /// <summary>Desabilita a interação com o campo.</summary>
    [Parameter] public bool Disabled { get; set; }
    /// <summary>Exibe o valor sem permitir sua edição pelo usuário.</summary>
    [Parameter] public bool ReadOnly { get; set; }

    /// <summary>Nome lógico do campo. Use com validators irmãos (<c>&lt;OmniRequiredValidator Component="email" /&gt;</c>).
    /// Default = nome da propriedade extraído do <see cref="ValueExpression"/>.</summary>
    [Parameter] public string? Name { get; set; }

    /// <summary>
    /// Stable HTML id applied to the actual focusable input element. Composite
    /// controls without a single native input apply it to their focus root.
    /// Wrapper elements continue to receive unmatched component attributes.
    /// </summary>
    [Parameter] public string? InputId { get; set; }

    // ─── Validação per-input (estilo MudBlazor) ────────────────────────────

    /// <summary>Marca o campo como obrigatório — valor default/vazio dispara <see cref="RequiredError"/>.</summary>
    [Parameter] public bool Required { get; set; }

    /// <summary>Mensagem exibida quando <see cref="Required"/> = true e o valor é default/empty.</summary>
    [Parameter] public string? RequiredError { get; set; }

    /// <summary>
    /// Delegate de validação polimórfico. Aceita várias formas:
    /// <list type="bullet">
    ///   <item><c>Func&lt;TValue?, bool&gt;</c> — false = erro genérico "Inválido".</item>
    ///   <item><c>Func&lt;TValue?, string?&gt;</c> — string null = OK, qualquer outra = mensagem.</item>
    ///   <item><c>Func&lt;TValue?, IEnumerable&lt;string&gt;&gt;</c> — múltiplas mensagens.</item>
    ///   <item><c>Func&lt;TValue?, Task&lt;string?&gt;&gt;</c> — async (uniqueness check em server, etc.).</item>
    ///   <item><c>Func&lt;TValue?, Task&lt;IEnumerable&lt;string&gt;&gt;&gt;</c> — async multi.</item>
    ///   <item><c>Func&lt;TValue?, CancellationToken, Task&lt;string?&gt;&gt;</c> — async cancelável.</item>
    ///   <item><c>Func&lt;TValue?, CancellationToken, Task&lt;IEnumerable&lt;string&gt;&gt;&gt;</c> — async multi cancelável.</item>
    ///   <item><see cref="ValidationAttribute"/> — reusa <c>[Range]</c>, <c>[EmailAddress]</c>, etc.</item>
    /// </list>
    /// </summary>
    [Parameter] public object? Validation { get; set; }

    /// <summary>
    /// Quando true, valida apenas após o user mexer no campo (touched). Evita
    /// erros vermelhos na primeira render do formulário. Default <c>true</c>.
    /// </summary>
    [Parameter] public bool OnlyValidateIfDirty { get; set; } = true;

    // ─── Public API ────────────────────────────────────────────────────────

    /// <summary>FieldIdentifier construído a partir de <see cref="ValueExpression"/>.</summary>
    public FieldIdentifier FieldId { get; private set; }

    /// <summary>True após <see cref="ValueExpression"/> ter sido cabeada.</summary>
    public bool HasFieldIdentifier { get; private set; }

    /// <summary>Nome final do campo — explicit <see cref="Name"/> > nome da propriedade do FieldId.</summary>
    public string ResolvedName => Name ?? (HasFieldIdentifier ? FieldId.FieldName : string.Empty);

    /// <summary>Mensagens de validação no <see cref="EditContext"/> pro <see cref="FieldId"/>.</summary>
    public IEnumerable<string> ValidationMessages =>
        HasFieldIdentifier && EditContext is not null
            ? EditContext.GetValidationMessages(FieldId)
            : Array.Empty<string>();

    /// <summary>True quando há mensagens de validação para este field.</summary>
    protected bool IsInvalid => ValidationMessages.Any();

    /// <summary>True após o user ter alterado o valor pelo menos uma vez.</summary>
    public bool IsDirty => _isDirty;

    /// <summary>Pega o valor como object (interface IOmniFormComponent).</summary>
    object? IOmniFormComponent.GetValue() => Value;

    FieldIdentifier IOmniFormComponent.FieldIdentifier => FieldId;

    bool IOmniFormComponent.HasValue => HasFieldValue(Value);

    // ─── Lifecycle ─────────────────────────────────────────────────────────

    // Unregister must see the original key even after Blazor sets Name.
    string IOmniFormComponent.ResolvedName => _registeredName ?? ResolvedName;

    protected override void OnParametersSet()
    {
        var field = ValueExpression is null ? default : FieldIdentifier.Create(ValueExpression);
        if (!field.Equals(FieldId))
        {
            var notify = HasFieldIdentifier && _messageStore is not null && _messageStore[FieldId].Any();
            if (HasFieldIdentifier) _messageStore?.Clear(FieldId);
            FieldId = field;
            HasFieldIdentifier = ValueExpression is not null;
            InvalidateBinding();
            if (notify) _editContext?.NotifyValidationStateChanged();
        }

        if (!ReferenceEquals(_registeredForm, FormRegistry) || _registeredName != ResolvedName)
            Unregister();
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (IsDisposed || _registeredForm is not null || FormRegistry is null || ResolvedName.Length == 0)
            return;

        _registeredName = ResolvedName;
        _registeredForm = FormRegistry;
        _registeredForm.RegisterComponent(this);
    }

    private void Unregister()
    {
        _registeredForm?.UnregisterComponent(this);
        _registeredForm = null;
        _registeredName = null;
    }

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        // Compare before Blazor replaces Value. A binding echo of our own edit
        // must not invalidate its pending callback or validation.
        if (parameters.TryGetValue<TValue?>(nameof(Value), out var incoming)
            && !EqualityComparer<TValue?>.Default.Equals(Value, incoming))
        {
            InvalidateValue();
        }
        return base.SetParametersAsync(parameters);
    }

    private void InvalidateBinding()
    {
        _isDirty = false;
        InvalidateValue();
    }

    private void InvalidateValue()
    {
        ++_bindingRevision;
        CancellationTokenSource? validation;
        lock (_validationSync)
        {
            ++_validationVersion;
            validation = _validationCts;
            _validationCts = null;
        }
        CancelSafely(validation);
    }

    /// <summary>Determines whether a user edit commits a different bound value.</summary>
    protected virtual bool IsSameValue(TValue? current, TValue? next) =>
        EqualityComparer<TValue>.Default.Equals(current, next);

    /// <summary>Atualiza o valor + notifica EditContext + dispara <see cref="Validation"/> per-input.</summary>
    protected Task SetValueAsync(TValue? value)
    {
        if (IsSameValue(Value, value)) return Task.CompletedTask;

        InvalidateValue();
        Value = value;
        return NotifyEditAsync();
    }

    private protected async Task NotifyEditAsync(Func<Task>? publish = null)
    {
        // A query selection changes the field without replacing the explicit key collection.
        if (publish is not null) InvalidateValue();
        _isDirty = true;

        int revision = _bindingRevision;
        if (publish is not null) await publish();
        else if (ValueChanged.HasDelegate) await ValueChanged.InvokeAsync(Value);
        if (IsDisposed || revision != _bindingRevision) return;
        if (HasFieldIdentifier)
        {
            // NotifyFieldChanged invokes subscribers synchronously. The guard
            // prevents our own handler from starting a duplicate validation;
            // SetValueAsync awaits the canonical pass immediately below.
            _notifyingOwnFieldChange = true;
            try
            {
                EditContext?.NotifyFieldChanged(FieldId);
            }
            finally
            {
                _notifyingOwnFieldChange = false;
            }
        }

        // Sincronicamente roda os validators per-input do MudBlazor-style.
        // (DataAnnotationsValidator e sibling validators rodam via OnFieldChanged.)
        await ValidateAsync();
    }

    /// <summary>
    /// Roda <see cref="Required"/> + <see cref="Validation"/> e empurra/limpa mensagens
    /// no <see cref="EditContext"/>. Idempotente. Pode ser chamado externamente.
    /// Se outra validação começar antes desta terminar, somente o resultado mais
    /// recente é publicado.
    /// </summary>
    public Task ValidateAsync() => ValidateAsync(CancellationToken.None);

    private protected virtual string? SelectionError(TValue? value) => null;

    /// <summary>
    /// Cancellable validation overload. Cancellation prevents the result from
    /// being published and is propagated to validators that accept a token.
    /// </summary>
    public async Task ValidateAsync(CancellationToken cancellationToken)
    {
        if (!HasFieldIdentifier || _editContext is null || _messageStore is null) return;
        if (OnlyValidateIfDirty && !_isDirty) return;

        var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationTokenSource? previous;
        long version;
        lock (_validationSync)
        {
            if (IsDisposed)
            {
                cts.Dispose();
                return;
            }

            version = ++_validationVersion;
            previous = _validationCts;
            _validationCts = cts;
        }
        CancelSafely(previous);

        var context = _editContext;
        var store = _messageStore;
        var field = FieldId;
        var value = Value;
        IReadOnlyList<string> errors;

        try
        {
            if (Required && !HasFieldValue(value))
            {
                errors = [RequiredError ?? Texts.Required];
            }
            else if (SelectionError(value) is { } error)
            {
                errors = [error];
            }
            else if (Validation is not null)
            {
                errors = await DispatchValidationAsync(Validation, value, cts.Token);
            }
            else
            {
                errors = [];
            }

            bool isCurrent;
            lock (_validationSync)
            {
                isCurrent = !IsDisposed
                    && version == _validationVersion
                    && ReferenceEquals(_validationCts, cts);
            }

            if (!isCurrent
                || cts.IsCancellationRequested
                || !EqualityComparer<TValue?>.Default.Equals(value, Value)
                || !ReferenceEquals(context, _editContext)
                || !ReferenceEquals(store, _messageStore)
                || !field.Equals(FieldId))
            {
                return;
            }

            // Compare only this component's store. Other validators own their notifications.
            if (errors.Count == 0
                ? !store[field].Any()
                : store[field].SequenceEqual(errors.Where(static error => !string.IsNullOrWhiteSpace(error)), StringComparer.Ordinal))
                return;

            store.Clear(field);
            foreach (string error in errors)
            {
                if (!string.IsNullOrWhiteSpace(error)) store.Add(field, error);
            }
            context.NotifyValidationStateChanged();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Superseded validation: latest-wins by design.
        }
        finally
        {
            lock (_validationSync)
            {
                if (ReferenceEquals(_validationCts, cts)) _validationCts = null;
            }
            cts.Dispose();
        }
    }

    private async Task<IReadOnlyList<string>> DispatchValidationAsync(
        object validation,
        TValue? value,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        switch (validation)
        {
            case Func<TValue?, bool> validate:
                return validate(value) ? [] : [Texts.InvalidValue];
            case Func<TValue?, string?> validate:
                return Single(validate(value));
            case Func<TValue?, IEnumerable<string>> validate:
                return Materialize(validate(value));
            case Func<TValue?, Task<string?>> validate:
                return Single(await validate(value));
            case Func<TValue?, Task<IEnumerable<string>>> validate:
                return Materialize(await validate(value));
            case Func<TValue?, CancellationToken, Task<string?>> validate:
                return Single(await validate(value, cancellationToken));
            case Func<TValue?, CancellationToken, Task<IEnumerable<string>>> validate:
                return Materialize(await validate(value, cancellationToken));
            case ValidationAttribute attribute:
                return Materialize(RunAttribute(attribute, value));
            default:
                return [];
        }

        static IReadOnlyList<string> Single(string? message)
            => string.IsNullOrWhiteSpace(message) ? [] : [message];

        static IReadOnlyList<string> Materialize(IEnumerable<string>? source)
        {
            if (source is null) return [];

            List<string>? result = null;
            foreach (string message in source)
            {
                if (string.IsNullOrWhiteSpace(message)) continue;
                (result ??= []).Add(message);
            }
            return result ?? [];
        }
    }

    /// <summary>
    /// Whether the bound value counts as filled in, for <see cref="Required"/> and for
    /// <see cref="IOmniFormComponent.HasValue"/>. An empty string or an empty collection
    /// counts as missing: a multi-value input bound to an empty list has nothing selected,
    /// which is precisely what Required exists to reject. Checked after the string case,
    /// since string is itself an <see cref="System.Collections.IEnumerable"/>.
    /// </summary>
    private protected virtual bool HasFieldValue(TValue? value)
    {
        if (value is null) return false;
        if (value is string text) return !string.IsNullOrEmpty(text);
        // Count first: the multi-value inputs bind List<T> and T[], which answer
        // from a field. Only shapes without a non-generic ICollection (HashSet<T>
        // among them) fall through to enumeration, where boxing an enumerator to
        // look at one element is the price of not knowing the element type here.
        if (value is System.Collections.ICollection collection) return collection.Count > 0;
        if (value is System.Collections.IEnumerable sequence)
        {
            foreach (object? _ in sequence) return true;
            return false;
        }
        return !EqualityComparer<TValue?>.Default.Equals(value, default);
    }

    private IEnumerable<string> RunAttribute(ValidationAttribute attr, TValue? value)
    {
        object model = EditContext?.Model ?? new object();
        var ctx = new ValidationContext(model, Name ?? typeof(TValue).Name, serviceProvider: null, items: null)
        {
            MemberName = HasFieldIdentifier ? FieldId.FieldName : Name
        };
        var result = attr.GetValidationResult(value, ctx);
        return result == ValidationResult.Success || result is null
            ? Array.Empty<string>()
            : new[] { result.ErrorMessage ?? Texts.InvalidValue };
    }

    // ─── EditContext wiring ────────────────────────────────────────────────

    private Action? _renderValidation;

    private void AttachContext()
    {
        if (_editContext is null) return;
        _renderValidation ??= RenderValidationIfChanged;
        _editContext.OnValidationStateChanged += OnValidationStateChanged;
        _editContext.OnFieldChanged += OnFieldChanged;
        _messageStore = new ValidationMessageStore(_editContext);
    }

    private void DetachContext()
    {
        if (_editContext is null) return;
        _editContext.OnValidationStateChanged -= OnValidationStateChanged;
        _editContext.OnFieldChanged -= OnFieldChanged;
        _messageStore?.Clear();
        _messageStore = null;
    }

    private void OnValidationStateChanged(object? sender, ValidationStateChangedEventArgs e)
    {
        if (IsDisposed || !ReferenceEquals(sender, _editContext)) return;
        Task render = RenderAfterValidationAsync();
        if (!render.IsCompletedSuccessfully) ObserveTask(render, "FormComponent.ValidationRender");
    }

    private void RenderValidationIfChanged()
    {
        if (!IsDisposed && ShouldRenderValidation()) StateHasChanged();
    }

    private void OnFieldChanged(object? sender, FieldChangedEventArgs e)
    {
        // Quando OUTRO campo muda (ex: confirma-senha em CompareValidator),
        // alguns inputs precisam revalidar. Default: revalida apenas se for
        // o próprio campo (já feito em SetValueAsync). Subclasses podem
        // overridar pra revalidar em mudanças cross-field.
        if (!_notifyingOwnFieldChange
            && HasFieldIdentifier
            && e.FieldIdentifier.Equals(FieldId))
        {
            ObserveTask(ValidateFromEventAsync(), "FormComponent.ValidationEvent");
        }
    }

    private async Task ValidateFromEventAsync()
    {
        try
        {
            await InvokeAsync(ValidateAsync);
        }
        catch (OperationCanceledException)
        {
            // Component disposal or a newer validation cancelled this pass.
        }
        catch (Exception exception)
        {
            await ReportExceptionSafelyAsync(exception);
        }
    }

    // Components that only display a validity flag can skip notifications
    // that do not change that flag. Other inputs may render full messages.
    private bool? _renderedValidityFlag;

    private protected bool TrackInvalid<TComponent>(bool hasCustomContent = false)
    {
        var invalid = IsInvalid;
        // A consumer subclass or template can display the messages themselves.
        _renderedValidityFlag = !hasCustomContent && GetType() == typeof(TComponent) ? invalid : null;
        return invalid;
    }

    private protected virtual bool ShouldRenderValidation()
        => _renderedValidityFlag is null || _renderedValidityFlag != IsInvalid;

    private async Task RenderAfterValidationAsync()
    {
        try
        {
            await InvokeAsync(_renderValidation!);
        }
        catch (ObjectDisposedException) when (IsDisposed)
        {
            // A late EditContext notification raced with component disposal.
        }
        catch (InvalidOperationException) when (IsDisposed)
        {
            // The renderer is already gone.
        }
    }

    private async Task ReportExceptionSafelyAsync(Exception exception)
    {
        try
        {
            await DispatchExceptionAsync(exception);
        }
        catch when (IsDisposed)
        {
            // The renderer was released while reporting the original failure.
        }
    }

    /// <summary>Marca o campo como dirty (touched). Útil ao chamar Validate manualmente.</summary>
    public void MarkAsDirty() => _isDirty = true;

    /// <summary>Reseta o estado dirty (sem alterar o valor) — usado pelo OmniForm.ResetTouched.</summary>
    public void ResetDirty() => _isDirty = false;

    public virtual void Dispose()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0) return;

        InvalidateBinding();
        Unregister();
        DetachContext();
        GC.SuppressFinalize(this);
    }

    private bool IsDisposed => Volatile.Read(ref _disposeState) != 0;

    private static void CancelSafely(CancellationTokenSource? source)
    {
        if (source is null) return;

        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The validation operation owns disposal and may have completed concurrently.
        }
    }
}
