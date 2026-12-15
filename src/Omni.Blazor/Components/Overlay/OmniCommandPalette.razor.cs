using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Logging;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniCommandPalette
{
    private bool _disposed;

    [Inject] private ILogger<OmniCommandPalette> Logger { get; set; } = default!;

    private void OnInput(ChangeEventArgs e)
    {
        if (_disposed) return;
        ResetSearchState();
        _query = e.Value?.ToString() ?? "";
        Recompute();

        if (CommandSource is { } source && AtRoot && !string.IsNullOrWhiteSpace(_query))
        {
            ObserveTask(TriggerSearchAsync(source, _query), "OmniCommandPalette.Search");
        }
    }

    private void CancelSearch()
    {
        var pending = _debounceCts;
        _debounceCts = null;
        pending?.Cancel();
        pending?.Dispose();
    }

    private async Task TriggerSearchAsync(Func<string, Task<IEnumerable<OmniCommand>>> source, string query)
    {
        var current = new CancellationTokenSource();
        _debounceCts = current;
        var token = current.Token;

        try
        {
            await Task.Delay(SearchDebounce, token);
            token.ThrowIfCancellationRequested();
            _loading = true;
            StateHasChanged();

            List<OmniCommand> commands;
            try
            {
                var results = await source(query);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                commands = results?.Where(command => command is not null).ToList() ?? [];
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (!token.IsCancellationRequested)
                {
                    Logger.LogWarning(exception, "Command search failed. Keeping local matches.");
                }

                return;
            }

            if (ReferenceEquals(_debounceCts, current))
            {
                _dynamic = commands;
                _dynamicSet = new(commands);
            }
        }
        catch (OperationCanceledException)
        {
            // Both the debounce and the provider may be cancelled.
        }
        finally
        {
            if (ReferenceEquals(_debounceCts, current))
            {
                _debounceCts = null;
                current.Dispose();
                _loading = false;
                Recompute();
                StateHasChanged();
            }
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        if (firstRender)
        {
            if (EnableHotkey)
            {
                try
                {
                    var handle = await Hotkeys.RegisterAsync(HotKey, OnHotkeyAsync, preventDefault: true);
                    if (_disposed) await handle.DisposeAsync();
                    else _hotkeyHandle = handle;
                }
                catch { /* SSR / JS gone */ }
                if (_disposed) return;
            }
            if (EnableHistory && !_historyLoaded)
            {
                _historyLoaded = true;
                try
                {
                    var history = await History.LoadAsync(HistoryKey);
                    if (_disposed) return;
                    _history = history;
                    Recompute();
                    StateHasChanged();
                }
                catch { /* best-effort */ }
            }
        }
        if (_refocus)
        {
            _refocus = false;
            try { await _inputRef.FocusAsync(); } catch { }
        }
        if (!_disposed && _scrollPending)
        {
            _scrollPending = false;
            try { await JS.InvokeVoidAsync("scrollIntoView", $"#{_id}-item-{_highlightedIndex}", "nearest"); }
            catch { }
        }
    }

    private Task OnHotkeyAsync(KeyboardEventArgs e) => SetOpenAsync(true);

    private async Task SetOpenAsync(bool v)
    {
        if (_disposed || Open == v) return;
        Open = v;
        if (v)
        {
            _pageStack.Clear();
            ResetSearchState();
            Recompute();
        }
        if (OpenChanged.HasDelegate) await OpenChanged.InvokeAsync(v);
        if (!_disposed) StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        CancelSearch();
        if (_hotkeyHandle is not null)
        {
            try { await _hotkeyHandle.DisposeAsync(); } catch { }
            _hotkeyHandle = null;
        }
        GC.SuppressFinalize(this);
    }
}
