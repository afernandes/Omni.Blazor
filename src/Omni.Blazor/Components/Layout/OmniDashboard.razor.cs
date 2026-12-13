using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDashboard : IAsyncDisposable
{
    [Inject] private IWorkspacePresetStore Store { get; set; } = default!;
    /// <summary>Widget catalog and current positions. Use two-way binding to accept edits.</summary>
    [Parameter, EditorRequired] public DashboardLayout Layout { get; set; } = default!;
    /// <summary>Raised after moves, resizing, visibility changes and valid imports.</summary>
    [Parameter] public EventCallback<DashboardLayout> LayoutChanged { get; set; }
    /// <summary>Renders caller-owned content for each known widget.</summary>
    [Parameter, EditorRequired] public RenderFragment<DashboardWidget> WidgetTemplate { get; set; } = default!;
    /// <summary>Shared filter and refresh controls.</summary>
    [Parameter] public RenderFragment? Toolbar { get; set; }
    /// <summary>Optional preference key. Include the organization and user identifiers for shared devices.</summary>
    [Parameter] public string? PersistKey { get; set; }
    /// <summary>Label for import and export.</summary>
    [Parameter] public string DocumentLabel { get; set; } = "JSON";
    /// <summary>Accessible label for horizontal span controls.</summary>
    [Parameter] public string WidthLabel { get; set; } = "Largura";
    /// <summary>Accessible label for vertical span controls.</summary>
    [Parameter] public string HeightLabel { get; set; } = "Altura";
    /// <summary>Refresh period. Values below one second disable polling.</summary>
    [Parameter] public TimeSpan RefreshInterval { get; set; }
    /// <summary>Optional serialized refresh operation. Observe the cancellation token.</summary>
    [Parameter] public Func<CancellationToken, Task>? Refresh { get; set; }

    private readonly CancellationTokenSource _lifetime = new();
    private string RootCss => CssBuilder.Default("omni-dashboard").AddClass(Class).Build();
    private bool _editing;
    private string? _drag;
    private string? _loaded;
    private string _document = "";
    private string _status = "";
    private int _revision;
    private Task? _loop;

    private static string TileStyle(DashboardWidget tile) =>
        $"--dashboard-width:{tile.Width};--dashboard-height:{tile.Height}";

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_lifetime.IsCancellationRequested) return;
        if (_loop is null && Refresh != null && RefreshInterval >= TimeSpan.FromSeconds(1))
            _loop = RefreshAsync(_lifetime.Token);
        if (_loaded == PersistKey) return;
        _loaded = PersistKey;
        var revision = ++_revision;
        if (string.IsNullOrWhiteSpace(_loaded)) return;
        var json = await Store.ReadAsync("dashboard." + _loaded, _lifetime.Token);
        if (!_lifetime.IsCancellationRequested && revision == _revision && json != null && Layout.TryRestore(json, out var restored))
            await PublishAsync(restored);
    }

    private async Task RefreshAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                var interval = RefreshInterval;
                var refresh = Refresh;
                if (refresh is null || interval < TimeSpan.FromSeconds(1)) break;
                await Task.Delay(interval, token);
                if (refresh != Refresh || interval != RefreshInterval) continue;
                await refresh(token);
                if (!token.IsCancellationRequested) await InvokeAsync(StateHasChanged);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception e) { await DispatchExceptionAsync(e); }
        finally { _loop = null; }
    }

    private void ToggleEditor()
    {
        _revision++;
        _editing = !_editing;
        _document = Layout.Export();
        _status = "";
    }

    private async Task PublishAsync(DashboardLayout next)
    {
        _revision++;
        _document = next.Export();
        _status = "";
        await LayoutChanged.InvokeAsync(next);
    }

    private Task MoveAsync(string id, int index) => PublishAsync(Layout.Move(id, index));
    private Task DropAsync(int index) => _editing && _drag != null ? MoveAsync(_drag, index) : Task.CompletedTask;
    private Task ResizeAsync(DashboardWidget widget, ChangeEventArgs args, bool width) =>
        int.TryParse(args.Value?.ToString(), out int size) && size is >= 1 and <= 12
            ? PublishAsync(Layout.Resize(widget.Id, width ? size : widget.Width, width ? widget.Height : size))
            : Task.CompletedTask;

    private Task ImportAsync()
    {
        if (Layout.TryRestore(_document, out var next)) return PublishAsync(next);
        _status = Texts.InvalidValue;
        return Task.CompletedTask;
    }

    private async Task SaveAsync()
    {
        int revision = ++_revision;
        var saved = await Store.WriteAsync("dashboard." + PersistKey, Layout.Export(), _lifetime.Token);
        if (revision == _revision) _status = saved ? "✓" : "×";
    }

    public async ValueTask DisposeAsync()
    {
        _revision++;
        await _lifetime.CancelAsync();
        if (_loop is not null) await _loop;
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
