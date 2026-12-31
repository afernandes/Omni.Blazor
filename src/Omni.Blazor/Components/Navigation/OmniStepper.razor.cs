using Microsoft.AspNetCore.Components;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniStepper : IDisposable
{
    /// <summary>Optional asynchronous guard for user navigation. Receives the current index, destination index and cancellation token. Return false to stay on the current step.</summary>
    [Parameter] public Func<int, int, CancellationToken, Task<bool>>? CanChangeAsync { get; set; }

    private CancellationTokenSource? _validation;
    private bool _disposed;

    /// <summary>Label enabling the skip action for a non-final optional step.</summary>
    [Parameter] public string? SkipText { get; set; }

    /// <summary>Reports the index of a successfully skipped step after navigation.</summary>
    [Parameter] public EventCallback<int> OnSkipped { get; set; }

    /// <summary>Custom footer with access to guarded navigation actions and current availability.</summary>
    [Parameter] public RenderFragment<OmniStepper>? Actions { get; set; }

    /// <summary>True while a transition or completion is in progress.</summary>
    public bool Busy { get; private set; }

    protected override void OnInitialized()
    {
        RegisterParameter<int>(nameof(ActiveStep))
            .WithParameter(() => ActiveStep)
            .WithChangeHandler(() => _validation?.Cancel())
            .Attach();
    }

    /// <summary>Zero-based index of the active step. Two-way bindable via @bind-ActiveStep.</summary>
    [Parameter] public int ActiveStep { get; set; }
    /// <summary>Raised when the active step changes, carrying the new zero-based index.</summary>
    [Parameter] public EventCallback<int> ActiveStepChanged { get; set; }
    /// <summary>When true, steps must be completed in order: you cannot jump forward past the next step or click a pending step. Default true.</summary>
    [Parameter] public bool Linear { get; set; } = true;
    /// <summary>Raised when the complete button on the last step is clicked.</summary>
    [Parameter] public EventCallback OnComplete { get; set; }
    /// <summary>Label of the "next step" button. Default "Próximo".</summary>
    [Parameter] public string? NextText { get; set; }
    private string EffNextText => NextText ?? Texts.Next;
    /// <summary>Label of the "previous step" button. Default "Voltar".</summary>
    [Parameter] public string? PrevText { get; set; }
    private string EffPrevText => PrevText ?? Texts.Back;
    /// <summary>Label of the final "complete" button shown on the last step. Default "Concluir".</summary>
    [Parameter] public string? CompleteText { get; set; }
    private string EffCompleteText => CompleteText ?? Texts.Complete;

    private readonly HashSet<OmniStep> _skipped = new();

    internal enum StepStatus { Done, Active, Pending, Skipped }

    internal void RefreshStep() => StateHasChanged();

    /// <summary>Whether an earlier enabled step is available.</summary>
    public bool CanGoBack => !Busy && PreviousStep >= 0;

    /// <summary>Whether a later enabled step is available.</summary>
    public bool CanAdvance => !Busy && NextStep >= 0;

    /// <summary>Whether the current step can be skipped.</summary>
    public bool CanSkip => CanAdvance && ActiveStepInstance is { Optional: true, Disabled: false };

    /// <summary>Move to the next enabled step through the configured guard.</summary>
    public Task NextAsync() => GoToAsync(NextStep);

    /// <summary>Move to the previous enabled step through the configured guard.</summary>
    public Task PreviousAsync() => GoToAsync(PreviousStep);

    /// <summary>Skip an optional step through the same guard as normal navigation.</summary>
    public Task SkipAsync() => CanSkip ? GoToAsync(NextStep, true) : Task.CompletedTask;

    /// <summary>Invoke completion only on the final enabled step.</summary>
    public Task CompleteAsync() => OnCompleteClickAsync();

    private readonly List<OmniStep> _steps = new();

    private string RootCss => CssBuilder.Default("omni-stepper")
        .AddClass(Class)
        .Build();

    private OmniStep? ActiveStepInstance =>
        ActiveStep >= 0 && ActiveStep < _steps.Count ? _steps[ActiveStep] : null;

    internal void Register(OmniStep step)
    {
        if (!_steps.Contains(step)) { _steps.Add(step); StateHasChanged(); }
    }
    internal void Unregister(OmniStep step)
    {
        if (!_steps.Remove(step) || _disposed) return;
        _skipped.Remove(step);
        _validation?.Cancel();
        StateHasChanged();
    }

    private StepStatus StatusOf(int idx) =>
        idx < ActiveStep ? (_skipped.Contains(_steps[idx]) ? StepStatus.Skipped : StepStatus.Done) :
        idx == ActiveStep ? StepStatus.Active : StepStatus.Pending;

    private int PreviousStep => FindEnabledStep(-1);
    private int NextStep => FindEnabledStep(1);

    private int FindEnabledStep(int direction)
    {
        for (var index = ActiveStep + direction; index >= 0 && index < _steps.Count; index += direction)
        {
            if (!_steps[index].Disabled) return index;
        }
        return -1;
    }

    private bool CanNavigate(int index) =>
        index >= 0 && index < _steps.Count && index != ActiveStep && !_steps[index].Disabled &&
        (!Linear || index < ActiveStep || index == NextStep);

    private async Task GoToAsync(int index, bool skip = false)
    {
        if (_disposed || Busy || !CanNavigate(index)) return;

        var from = ActiveStep;
        var source = ActiveStepInstance;
        var target = _steps[index];
        Busy = true;
        if (Actions is not null) StateHasChanged();
        try
        {
            if (CanChangeAsync is not null && !await ValidateAsync(CanChangeAsync, from, index)) return;
            if (_disposed || ActiveStep != from || source != ActiveStepInstance ||
                !CanNavigate(index) || _steps[index] != target) return;

            if (skip && source is not { Optional: true, Disabled: false }) return;
            if (source is not null && index > from)
            {
                if (skip) _skipped.Add(source);
                else _skipped.Remove(source);
            }
            ActiveStep = index;
            await ActiveStepChanged.InvokeAsync(index);
            if (skip && !_disposed) await OnSkipped.InvokeAsync(from);
        }
        finally
        {
            Busy = false;
            if (!_disposed) StateHasChanged();
        }
    }

    private async Task<bool> ValidateAsync(Func<int, int, CancellationToken, Task<bool>> guard, int from, int to)
    {
        using var operation = new CancellationTokenSource();
        _validation = operation;
        try
        {
            return await guard(from, to, operation.Token) && !operation.IsCancellationRequested;
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            _validation = null;
        }
    }

    private async Task OnCompleteClickAsync()
    {
        if (_disposed || Busy || ActiveStepInstance is null or { Disabled: true } || NextStep >= 0 || !OnComplete.HasDelegate) return;
        Busy = true;
        if (Actions is not null) StateHasChanged();
        try
        {
            await OnComplete.InvokeAsync();
        }
        finally
        {
            Busy = false;
            if (!_disposed) StateHasChanged();
        }
    }

    public void Dispose()
    {
        _disposed = true;
        _validation?.Cancel();
    }
}
