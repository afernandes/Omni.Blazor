using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Omni.Blazor.Components;

/// <summary>
/// Async validation and submission orchestration for <see cref="OmniForm{TModel}"/>.
/// Kept out of the Razor file so cancellation, latest-wins and exception-safety
/// invariants remain reviewable independently from the markup.
/// </summary>
public partial class OmniForm<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TModel>
    where TModel : class
{
    private readonly State.ParameterRegisterScope _rules = new();

    protected override Task OnParametersSetAsync() => _rules.DetectAllAsync();

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _rules.RegisterParameter<(Delegate?, Delegate?)>("ValidationRules")
            .WithParameter(() => (Validation, (Delegate?)ValidationAsyncWithCancellation ?? ValidationAsync))
            .WithChangeHandler(change =>
            {
                if (change.LastValue != change.Value) ResetValidation();
            })
            .Attach();
    }

    private static readonly PropertyInfo[] SnapshotProperties = typeof(TModel)
        .GetProperties(BindingFlags.Instance | BindingFlags.Public)
        .Where(static property => property.GetMethod is not null
            && property.SetMethod is not null
            && property.GetIndexParameters().Length == 0)
        .ToArray();

    private readonly object _validationSync = new();
    private CancellationTokenSource? _validationCts;
    private long _validationVersion;
    private FormSubmission? _submission;
    // An EditContext may be replaced while its callback still saves the same record.
    private readonly HashSet<object> _activeCallbacks = new(ReferenceEqualityComparer.Instance);
    private int _disposeState;
    private PropertySnapshot[]? _propertySnapshot;
    private TModel? _typedSnapshot;
    private Func<TModel, TModel>? _snapshotCopy;
    private HashSet<string>? _modifiedAtCapture;

    /// <summary>
    /// Optional AOT-safe deep-clone strategy invoked at capture and on every restore.
    /// Return a detached copy of the supplied model, including its mutable children.
    /// Without it, OmniForm captures a shallow snapshot of writable public properties.
    /// </summary>
    [Parameter]
    public Func<TModel, TModel>? SnapshotFactory { get; set; }

    /// <summary>
    /// Optional restore strategy paired with <see cref="SnapshotFactory"/>.
    /// It receives the current model first and a fresh copy of the captured snapshot second.
    /// </summary>
    [Parameter]
    public Action<TModel, TModel>? SnapshotRestorer { get; set; }

    /// <summary>Captures the current model state without reflection-based JSON serialization.</summary>
    public void Snapshot()
    {
        TModel? model = CurrentModel;
        if (model is null)
        {
            ClearSnapshot();
            return;
        }

        if (SnapshotFactory is not null)
        {
            var copy = SnapshotFactory;
            TModel snapshot = CopySnapshot(copy, model);
            _modifiedAtCapture = CaptureModifiedProperties(model);
            _snapshotCopy = copy;
            _typedSnapshot = snapshot;
            _propertySnapshot = null;
            return;
        }

        PropertySnapshot[] snapshotValues = new PropertySnapshot[SnapshotProperties.Length];
        for (int index = 0; index < SnapshotProperties.Length; index++)
        {
            PropertyInfo property = SnapshotProperties[index];
            snapshotValues[index] = new PropertySnapshot(property, property.GetValue(model));
        }
        _modifiedAtCapture = CaptureModifiedProperties(model);
        _propertySnapshot = snapshotValues;
        _typedSnapshot = null;
        _snapshotCopy = null;
    }

    private static TModel CopySnapshot(Func<TModel, TModel> copy, TModel source)
    {
        TModel result = copy(source) ?? throw new InvalidOperationException("SnapshotFactory returned null.");
        if (ReferenceEquals(source, result))
            throw new InvalidOperationException("SnapshotFactory must return a detached copy.");
        return result;
    }

    private HashSet<string>? CaptureModifiedProperties(TModel model)
    {
        if (_ctx is not { } context || !context.IsModified()) return null;

        // Even an empty set here means that nested or external fields were already dirty.
        var modified = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in SnapshotProperties)
        {
            if (context.IsModified(new FieldIdentifier(model, property.Name)))
                modified.Add(property.Name);
        }
        return modified;
    }

    private void RestoreModificationState(TModel model)
    {
        if (_ctx is not { } context || !context.IsModified()) return;
        if (_typedSnapshot is not null && _modifiedAtCapture is null)
        {
            context.MarkAsUnmodified();
            return;
        }

        foreach (var property in SnapshotProperties)
        {
            if (_modifiedAtCapture?.Contains(property.Name) == true) continue;
            // A shallow snapshot cannot undo in-place changes to mutable references.
            if (_typedSnapshot is null && !property.PropertyType.IsValueType && property.PropertyType != typeof(string))
                continue;
            context.MarkAsUnmodified(new FieldIdentifier(model, property.Name));
        }
    }

    private void ClearSnapshot()
    {
        _snapshotCopy = null;
        _typedSnapshot = null;
        _propertySnapshot = null;
        _modifiedAtCapture = null;
    }

    /// <summary>Restores the current model in place so existing bindings keep the same reference.</summary>
    public void Restore()
    {
        TModel? model = CurrentModel;
        if (model is null || (_typedSnapshot is null && _propertySnapshot is null)) return;

        CancelPendingValidation();
        if (_typedSnapshot is not null)
        {
            // Never hand the saved graph to live bindings, even through a custom restorer.
            TModel copy = CopySnapshot(_snapshotCopy!, _typedSnapshot);
            if (SnapshotRestorer is not null) SnapshotRestorer(model, copy);
            else CopyProperties(copy, model);
        }
        else
        {
            ApplySnapshot(model, _propertySnapshot!);
        }

        _syncStore?.Clear();
        _asyncStore?.Clear();
        RestoreModificationState(model);
        _ctx?.NotifyValidationStateChanged();
    }

    private static void CopyProperties(TModel source, TModel destination)
    {
        PropertySnapshot[] values = new PropertySnapshot[SnapshotProperties.Length];
        for (int index = 0; index < SnapshotProperties.Length; index++)
        {
            PropertyInfo property = SnapshotProperties[index];
            values[index] = new PropertySnapshot(property, property.GetValue(source));
        }
        ApplySnapshot(destination, values);
    }

    private static void ApplySnapshot(TModel destination, PropertySnapshot[] values)
    {
        PropertySnapshot[] rollback = new PropertySnapshot[values.Length];
        int applied = 0;
        try
        {
            for (; applied < values.Length; applied++)
            {
                PropertySnapshot value = values[applied];
                rollback[applied] = new PropertySnapshot(value.Property, value.Property.GetValue(destination));
                value.Property.SetValue(destination, value.Value);
            }
        }
        catch
        {
            for (int index = applied - 1; index >= 0; index--)
            {
                try { rollback[index].Property.SetValue(destination, rollback[index].Value); }
                catch { /* Preserve the original restore exception. */ }
            }
            throw;
        }
    }

    private readonly record struct PropertySnapshot(PropertyInfo Property, object? Value);

    /// <summary>
    /// Runs standard and synchronous custom validation first, then awaits
    /// async custom validation. Bypasses <see cref="ValidationDelay"/>.
    /// </summary>
    public Task<bool> ValidateAsync() => ValidateAsync(CancellationToken.None);

    /// <summary>
    /// Cancellable validation overload. A newer validation automatically
    /// supersedes this pass and prevents stale messages from becoming current.
    /// </summary>
    public async Task<bool> ValidateAsync(CancellationToken cancellationToken)
    {
        if (_ctx is not { } context) return false;
        var version = await RunValidationAsync(context, immediate: true, cancellationToken);
        return IsCurrent(context, version, cancellationToken) && !context.GetValidationMessages().Any();
    }

    /// <summary>Programmatically submit and await all validation.</summary>
    public Task SubmitAsync() => SubmitAsync(CancellationToken.None);

    /// <summary>Programmatically submit with cancellation support.</summary>
    public async Task SubmitAsync(CancellationToken cancellationToken)
    {
        FormSubmission submission;
        lock (_validationSync)
        {
            if (IsDisposed || cancellationToken.IsCancellationRequested || _ctx is null
                || _activeCallbacks.Contains(_ctx.Model) || _submission?.Blocks(_ctx) == true) return;

            _submission = submission = new FormSubmission(_ctx, cancellationToken);
        }

        try
        {
            var context = submission.Context;
            var version = await RunValidationAsync(context, immediate: true, cancellationToken, submission);
            lock (_validationSync)
            {
                // A superseded pass is neither a valid nor an invalid submission.
                if (!ReferenceEquals(_submission, submission) || !IsCurrent(context, version, cancellationToken))
                    return;

                submission.BeginCallback();
                _activeCallbacks.Add(context.Model);
            }

            var callback = context.GetValidationMessages().Any() ? OnInvalidSubmit : OnValidSubmit;
            await callback.InvokeAsync(context);
        }
        finally
        {
            lock (_validationSync)
            {
                if (submission.IsInvokingCallback) _activeCallbacks.Remove(submission.Context.Model);
                if (ReferenceEquals(_submission, submission)) _submission = null;
            }
        }
    }

    private bool IsCurrent(EditContext context, long? version, CancellationToken token)
    {
        lock (_validationSync)
        {
            return !IsDisposed && !token.IsCancellationRequested
                && version == _validationVersion && ReferenceEquals(context, _ctx);
        }
    }

    private Task RunCustomAsync(bool immediate, CancellationToken cancellationToken)
        => _ctx is { } context
            ? RunValidationAsync(context, immediate, cancellationToken)
            : Task.CompletedTask;

    private async Task<long?> RunValidationAsync(
        EditContext context,
        bool immediate,
        CancellationToken cancellationToken,
        FormSubmission? submission = null)
    {
        if (IsDisposed || cancellationToken.IsCancellationRequested) return null;
        if (immediate) CancelSafely(Interlocked.Exchange(ref _debounceCts, null));

        CancellationTokenSource linkedCts;
        CancellationTokenSource? previousCts;
        ValidationMessageStore localStore;
        long version;
        lock (_validationSync)
        {
            if (IsDisposed || !ReferenceEquals(context, _ctx) || cancellationToken.IsCancellationRequested)
                return null;

            if (submission is not null && !ReferenceEquals(_submission, submission)) return null;
            if (submission is null && _submission is { IsInvokingCallback: false }) _submission = null;

            linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            version = ++_validationVersion;
            previousCts = _validationCts;
            _validationCts = linkedCts;
            _asyncStore?.Clear();
            _asyncStore = localStore = new ValidationMessageStore(context);
        }

        var token = linkedCts.Token;
        var completed = false;
        try
        {
            CancelSafely(previousCts);
            token.ThrowIfCancellationRequested();
            if (immediate)
            {
                context.Validate();
            }
            else
            {
                RunSynchronousValidation(context);
            }

            token.ThrowIfCancellationRequested();
            if (ValidationAsyncWithCancellation is not null)
                await ValidationAsyncWithCancellation(context, localStore, token);
            else if (ValidationAsync is not null)
                await ValidationAsync(context, localStore);

            foreach (var participant in SnapshotValidationParticipants())
            {
                token.ThrowIfCancellationRequested();
                await participant.ValidateAsync(context, localStore, token);
            }

            if (!IsCurrent(context, version, token)) return null;
            context.NotifyValidationStateChanged();
            if (!immediate) await InvokeAsync(StateHasChanged);
            completed = IsCurrent(context, version, token);
            return completed ? version : null;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            if (!completed) localStore.Clear();
            lock (_validationSync)
            {
                if (ReferenceEquals(_validationCts, linkedCts)) _validationCts = null;
            }
            linkedCts.Dispose();
        }
    }

    private async Task RunFieldValidationSafelyAsync()
    {
        try
        {
            await InvokeAsync(() => RunCustomAsync(immediate: false, CancellationToken.None));
        }
        catch (OperationCanceledException)
        {
            // A newer field change or disposal superseded this pass.
        }
        catch (Exception exception)
        {
            await ReportExceptionSafelyAsync(exception);
        }
    }

    private Task OnSubmitHandler(EditContext context)
        => ReferenceEquals(context, _ctx) ? SubmitAsync() : Task.CompletedTask;

    // Explicit field validation still needs EditContext and DataAnnotations events.
    // Do not start a second whole-form validation from that same notification.
    private FieldIdentifier? _explicitValidationField;

    internal bool IsExplicitFieldValidation(FieldIdentifier field) => _explicitValidationField?.Equals(field) == true;

    internal void NotifyFieldValidation(EditContext context, FieldIdentifier field)
    {
        if (IsDisposed || !ReferenceEquals(context, _ctx)) return;

        bool wasModified = context.IsModified(field);
        var previous = _explicitValidationField;
        _explicitValidationField = field;
        try
        {
            context.NotifyFieldChanged(field);
        }
        finally
        {
            _explicitValidationField = previous;
            if (!wasModified) context.MarkAsUnmodified(field);
        }
    }

    void IOmniFormValidationParticipantRegistry.InvalidateFieldValidation(FieldIdentifier field)
        => InvalidateFieldValidation(field);

    internal void InvalidateFieldValidation(FieldIdentifier field)
    {
        // A structural edit can arrive through parameters without a field-change event.
        bool notify = _syncStore?[field].Any() == true || _asyncStore?[field].Any() == true;
        _syncStore?.Clear(field);
        _asyncStore?.Clear(field);
        CancelPendingValidation();
        if (notify) _ctx?.NotifyValidationStateChanged();
    }

    private void CancelPendingValidation()
    {
        var debounce = Interlocked.Exchange(ref _debounceCts, null);
        CancellationTokenSource? validation;
        lock (_validationSync)
        {
            ++_validationVersion;
            if (_submission is { IsInvokingCallback: false }) _submission = null;
            validation = _validationCts;
            _validationCts = null;
            // A validator may add messages before its first await. Do not expose
            // those partial results during the next edit's debounce interval.
            if (validation is not null) _asyncStore?.Clear();
        }
        CancelSafely(debounce);
        CancelSafely(validation);
    }

    private bool IsDisposed => Volatile.Read(ref _disposeState) != 0;

    private IOmniFormValidationParticipant[] SnapshotValidationParticipants()
    {
        lock (_validationSync) return [.. _validationParticipants];
    }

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

    private void RunSynchronousValidation(EditContext context)
    {
        _syncStore?.Clear();
        if (Validation is null) return;

        var store = _syncStore = new ValidationMessageStore(context);
        try
        {
            Validation(context, store);
        }
        catch
        {
            store.Clear();
            throw;
        }
        finally
        {
            // A nested pass or a context replacement may have detached this store.
            if (!ReferenceEquals(store, _syncStore)) store.Clear();
        }
    }
}
