using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniHtmlEditor
{
    /// <summary>Shows the formatting toolbar. Default true.</summary>
    [Parameter] public bool ShowToolbar { get; set; } = true;

    /// <summary>Design (WYSIWYG) or Source (raw HTML) view. Default Design.</summary>
    [Parameter] public HtmlEditorMode Mode { get; set; } = HtmlEditorMode.Design;

    /// <summary>Fired when the user changes between design and source views.</summary>
    [Parameter] public EventCallback<HtmlEditorMode> ModeChanged { get; set; }

    /// <summary>Custom toolbar content (<c>OmniHtmlEditorButton</c> tools). When null, a default toolbar renders.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Fired on every content change in design mode (per keystroke).</summary>
    [Parameter] public EventCallback<string> Input { get; set; }

    /// <summary>Fired whenever a command runs (carries the execCommand name).</summary>
    [Parameter] public EventCallback<string> Execute { get; set; }

    /// <summary>Height of the editor surface (CSS). Default 320px.</summary>
    [Parameter] public string Height { get; set; } = "320px";

    /// <summary>The current command/toolbar state (which buttons are active).</summary>
    public OmniHtmlEditorCommandState State { get; private set; } = new();

    /// <summary>Raised when <see cref="State"/> changes — tool buttons subscribe to re-render their active highlight.</summary>
    internal event Action? StateChanged;

    private ElementReference _contentRef;
    private DotNetObjectReference<OmniHtmlEditor>? _selfRef;
    private HtmlEditorMode _mode = HtmlEditorMode.Design;
    private string _html = "";
    private bool _dirty;
    private bool _created;
    private bool _pushHtml;
    private bool _disposed;
    private Task? _disposeTask;
    private readonly Dictionary<string, Func<Task>> _shortcuts = new();
    internal bool CanEdit => _created && !Disabled && !ReadOnly && !_disposed;

    private string RootCss => CssBuilder.Default("omni-he")
        .AddClass("omni-he-disabled", Disabled)
        .AddClass(Class)
        .Build();

    private string RootStyle => $"--omni-he-height:{Height};";

    // Decide whether to push Value into the DOM based on a PARAMETER change
    // (external set) — never on the post-event re-render that follows the editor's
    // own OnContentChanged (where Value lags the DOM until the next commit, and
    // pushing it would revert the user's edit + reset the caret).
    protected override void OnInitialized()
    {
        base.OnInitialized();
        _mode = Mode;
        _html = Value ?? "";
        RegisterParameter<string?>(nameof(Value)).WithParameter(() => Value)
            .WithChangeHandler(() =>
            {
                string next = Value ?? "";
                if (next == _html) return;
                _html = next;
                _dirty = false;
                _pushHtml = true;
                StateHasChanged();
            }).Attach();
        RegisterParameter<HtmlEditorMode>(nameof(Mode)).WithParameter(() => Mode)
            .WithChangeHandler(() =>
            {
                if (_mode == Mode) return;
                _mode = Mode;
                _pushHtml = true;
                StateHasChanged();
            }).Attach();
        // Default keyboard shortcuts (also handled by the JS keydown interceptor).
        RegisterShortcut("Ctrl+B", () => ExecuteCommandAsync("bold"));
        RegisterShortcut("Ctrl+I", () => ExecuteCommandAsync("italic"));
        RegisterShortcut("Ctrl+U", () => ExecuteCommandAsync("underline"));
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        if (firstRender)
        {
            _selfRef = DotNetObjectReference.Create(this);
            await JS.InvokeVoidAsync("htmlEditorCreate", _contentRef, _selfRef, _shortcuts.Keys.ToArray());
            if (_disposed)
            {
                await JS.InvokeVoidAsync("htmlEditorDestroy", _contentRef);
                return;
            }
            await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
            if (_disposed)
            {
                await JS.InvokeVoidAsync("htmlEditorDestroy", _contentRef);
                return;
            }
            _created = true;
            StateChanged?.Invoke();
            StateHasChanged();
        }
        else if (_pushHtml && _mode == HtmlEditorMode.Design)
        {
            // External Value change → push to the contenteditable (never via markup,
            // which would fight the browser and reset the caret).
            _pushHtml = false;
            await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
        }
    }

    // ─── Public API (used by tools + consumers) ───────────────────────────
    public async Task ExecuteCommandAsync(string name, string? value = null)
    {
        if (!CanEdit) return;
        var state = await JS.InvokeAsync<OmniHtmlEditorCommandState>("htmlEditorExec", _contentRef, name, value) ?? new();
        if (!CanEdit) return;
        State = state;
        if (Execute.HasDelegate) await Execute.InvokeAsync(name);
        if (!CanEdit || !ReferenceEquals(State, state)) return;
        if (State.Html is not null && State.Html != _html)
        {
            _html = State.Html;
            _dirty = true;
            await CommitAsync();
        }
        if (_disposed) return;
        StateChanged?.Invoke();
        if (!_disposed) StateHasChanged();
    }

    public ValueTask SaveSelectionAsync() => _disposed ? ValueTask.CompletedTask : JS.InvokeVoidAsync("htmlEditorSaveSelection", _contentRef);
    public ValueTask RestoreSelectionAsync() => _disposed ? ValueTask.CompletedTask : JS.InvokeVoidAsync("htmlEditorRestoreSelection", _contentRef);
    public ValueTask FocusAsync() => _disposed ? ValueTask.CompletedTask : JS.InvokeVoidAsync("htmlEditorFocus", _contentRef);

    public void RegisterShortcut(string key, Func<Task> handler)
    {
        if (_disposed) return;
        _shortcuts[key] = handler;
        if (_created && !_disposed) StateHasChanged();
    }
    public void UnregisterShortcut(string key)
    {
        if (_shortcuts.Remove(key) && _created && !_disposed) StateHasChanged();
    }

    internal HtmlEditorMode CurrentMode => _mode;

    // ─── JS callbacks ─────────────────────────────────────────────────────
    [JSInvokable]
    public async Task OnContentChanged(string html)
    {
        if (!CanEdit) return;
        _html = html;
        _dirty = true;
        if (Input.HasDelegate) await Input.InvokeAsync(html);
    }

    [JSInvokable]
    public void OnSelectionChanged(OmniHtmlEditorCommandState state)
    {
        if (_disposed) return;
        State = state ?? new();
        StateChanged?.Invoke();
        StateHasChanged();
    }

    [JSInvokable]
    public async Task OnShortcut(string key)
    {
        if (!CanEdit) return;
        if (_shortcuts.TryGetValue(key, out var handler)) await handler();
    }

    // ─── Internals ────────────────────────────────────────────────────────
    private async Task OnBlurAsync()
    {
        if (!_disposed && _dirty) await CommitAsync();
    }

    private async Task CommitAsync()
    {
        // Consume only this edit. Input can arrive while ValueChanged is awaiting the parent.
        _dirty = false;
        if ((Value ?? "") != _html)
        {
            await SetValueAsync(_html);
        }
    }

    private async Task OnSourceChangedAsync(ChangeEventArgs e)
    {
        if (_disposed || Disabled || ReadOnly) return;
        _html = e.Value?.ToString() ?? "";
        _dirty = true;
        await CommitAsync();
    }

    private async Task ToggleSourceAsync()
    {
        if (_disposed || Disabled) return;
        if (_mode == HtmlEditorMode.Design)
        {
            var html = await JS.InvokeAsync<string>("htmlEditorGetHtml", _contentRef);
            if (_disposed) return;
            _html = html;
            _mode = HtmlEditorMode.Source;
        }
        else
        {
            _mode = HtmlEditorMode.Design;
            await CommitAsync();
            if (_disposed) return;
            StateHasChanged();
            await JS.InvokeVoidAsync("htmlEditorSetHtml", _contentRef, _html);
        }
        if (!_disposed) await ModeChanged.InvokeAsync(_mode);
    }

    private async Task OnFormatAsync(ChangeEventArgs e)
    {
        await RestoreSelectionAsync();
        await ExecuteCommandAsync("formatBlock", e.Value?.ToString());
    }

    private async Task OnColorAsync(string command, ChangeEventArgs e)
    {
        await RestoreSelectionAsync();
        await ExecuteCommandAsync(command, e.Value?.ToString());
    }

    private async Task OnLinkAsync()
    {
        await SaveSelectionAsync();
        if (!CanEdit) return;
        var url = await JS.InvokeAsync<string?>("htmlEditorPrompt", Texts.LinkUrlPrompt, "https://");
        if (string.IsNullOrWhiteSpace(url)) return;
        url = UrlSafety.Sanitize(url);
        if (url is null) return;
        await RestoreSelectionAsync();
        await ExecuteCommandAsync("createLink", url);
    }

    public override void Dispose()
    {
        TaskObserver.Observe(DisposeAsync().AsTask(), operation: "OmniHtmlEditor.Dispose");
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(_disposeTask ??= DisposeCoreAsync());

    private async Task DisposeCoreAsync()
    {
        _disposed = true;
        base.Dispose();
        StateChanged = null;
        _shortcuts.Clear();
        try
        {
            if (_created) await JS.InvokeVoidAsync("htmlEditorDestroy", _contentRef);
        }
        catch (JSDisconnectedException) { }
        finally
        {
            _selfRef?.Dispose();
            _selfRef = null;
        }
    }

}
