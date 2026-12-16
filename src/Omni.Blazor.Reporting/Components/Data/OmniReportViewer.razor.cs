using Microsoft.AspNetCore.Components;
using Omni.Blazor.Reporting;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniReportViewer : IDisposable
{
    [Inject] private FileDownloadService Downloads { get; set; } = default!;
    /// <summary>Report session supplied by the application.</summary>
    [Parameter, EditorRequired] public IReportSource Source { get; set; } = default!;
    /// <summary>Typed parameter controls owned by the application.</summary>
    [Parameter] public RenderFragment? Parameters { get; set; }
    /// <summary>Optional renderer for the active page.</summary>
    [Parameter] public RenderFragment<IReadOnlyList<string>>? PageTemplate { get; set; }
    /// <summary>Optional thumbnail for a visible page number.</summary>
    [Parameter] public RenderFragment<int>? Thumbnail { get; set; }
    /// <summary>Delegates printing to an application-specific print dialog.</summary>
    [Parameter] public EventCallback<IReportSource> PrintRequested { get; set; }
    /// <summary>Localized print action label.</summary>
    [Parameter] public string PrintLabel { get; set; } = "Imprimir";
    /// <summary>Diagnostic callback for provider failures.</summary>
    [Parameter] public EventCallback<Exception> Failed { get; set; }

    private string RootCss => CssBuilder.Default("omni-report-viewer").AddClass(Class).Build();
    private IReportSource? _bound;
    private CancellationTokenSource? _request;
    private CancellationTokenSource? _download;
    private bool _exporting;
    private bool _loading;
    private int _number = 1;
    private int _zoom = 100;
    private string _status = "";
    private string _query = "";
    private IReadOnlyList<string> _lines = [];

    protected override Task OnParametersSetAsync()
    {
        if (ReferenceEquals(Source, _bound)) return Task.CompletedTask;
        ArgumentOutOfRangeException.ThrowIfLessThan(Source.PageCount, 1);
        _download?.Cancel();
        _download = null;
        _exporting = false;
        _bound = Source;
        _lines = [];
        _number = 1;
        return GoAsync(1);
    }

    private bool Matches(string line) => _query.Length > 0 && line.Contains(_query, StringComparison.CurrentCultureIgnoreCase);
    private Task FindAsync() => GoAsync(_number % Source.PageCount + 1, _query);

    public async Task GoAsync(int number, string? find = null)
    {
        if (_bound is null || number < 1 || number > Source.PageCount) return;
        _request?.Cancel();
        using var current = new CancellationTokenSource();
        _request = current;
        _loading = true;
        _status = "";
        var source = Source;
        try
        {
            for (int i = 0; i < source.PageCount; i++)
            {
                var lines = await source.PageAsync(number, current.Token);
                if (current.IsCancellationRequested) return;
                if (find is null || lines.Any(line => line.Contains(find, StringComparison.CurrentCultureIgnoreCase)))
                {
                    _number = number;
                    _lines = lines;
                    return;
                }
                number = number % source.PageCount + 1;
            }
            _status = "0";
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (current.IsCancellationRequested) return;
            _status = Texts.InvalidValue;
            await Failed.InvokeAsync(error);
        }
        finally
        {
            if (_request == current)
            {
                _loading = false;
                _request = null;
            }
        }
    }

    private async Task DownloadAsync(string format)
    {
        if (_exporting || !Source.Formats.Contains(format)) return;
        string type = format.ToLowerInvariant() switch
        {
            "pdf" => "application/pdf",
            "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "csv" => "text/csv",
            "html" => "text/html",
            _ => "application/octet-stream"
        };
        if (format.Length > 12 || !format.All(char.IsAsciiLetterOrDigit)) return;
        using var current = new CancellationTokenSource();
        _download = current;
        _exporting = true;
        try
        {
            await using var file = await Source.ExportAsync(format, current.Token);
            current.Token.ThrowIfCancellationRequested();
            await Downloads.DownloadAsync("report." + format.ToLowerInvariant(), file, type, current.Token);
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (current.IsCancellationRequested) return;
            _status = Texts.InvalidValue;
            await Failed.InvokeAsync(error);
        }
        finally
        {
            if (_download == current)
            {
                _download = null;
                _exporting = false;
            }
        }
    }

    public void Dispose()
    {
        _bound = null;
        _request?.Cancel();
        _download?.Cancel();
        GC.SuppressFinalize(this);
    }
}
