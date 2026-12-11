using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniDocumentViewer
{
    /// <summary>Document supplied directly. Do not combine with Provider.</summary>
    [Parameter] public DocumentSource? Source { get; set; }
    /// <summary>Cancellable provider for authorized document metadata. Do not combine with Source.</summary>
    [Parameter] public Func<CancellationToken, ValueTask<DocumentSource>>? Provider { get; set; }
    /// <summary>Optional renderer adapter; heavy document engines can live in consumer packages.</summary>
    [Parameter] public RenderFragment<DocumentSource>? ContentTemplate { get; set; }
    /// <summary>Custom document renderer receiving the active zoom percentage.</summary>
    [Parameter] public RenderFragment<DocumentViewContext>? ZoomTemplate { get; set; }

    /// <summary>Maximum plain-text characters retained/rendered. Default 1,000,000.</summary>
    [Parameter] public int MaxTextCharacters { get; set; } = 1_000_000;
    /// <summary>Diagnostic callback when metadata cannot be loaded or validated.</summary>
    [Parameter] public EventCallback<Exception> LoadFailed { get; set; }
    private readonly ItemsProviderCoordinator<DocumentSource> _requests = new();
    private DocumentSource? _document;
    private bool _loading, _error, _disposed;
    private long _version;
    private int _zoom = 100;
    private string RootCss => CssBuilder.Default("omni-document-viewer").AddClass(Class).Build();
    private string? ResourceUrl => SanitizeResource(_document?.Url);
    private string? PdfUrl => ResourceUrl is { } url ? url.Split('#')[0] + "#zoom=" + _zoom : null;

    protected override void OnInitialized()
    {
        RegisterParameter<(DocumentSource?, Func<CancellationToken, ValueTask<DocumentSource>>?, int)>(nameof(Source))
            .WithParameter(() => (Source, Provider, MaxTextCharacters))
            .WithChangeHandler(async _ => await ReloadAsync()).Attach();
    }

    /// <summary>Loads metadata and discards stale results after a newer request or disposal.</summary>
    public async Task ReloadAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed) return;
        long version = ++_version;
        _requests.CancelCurrent();
        _loading = true;
        _error = false;
        _document = null;
        StateHasChanged();
        try
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxTextCharacters);
            if (Source is not null && Provider is not null) throw new InvalidOperationException("Use Source or Provider, not both.");
            var document = Source;
            var provider = Provider;
            if (provider is not null)
            {
                var page = await _requests.LoadAsync(async (_, token) => new([await provider(token)], 1), new(null, 0, 1), TimeSpan.Zero, cancellationToken);
                if (_disposed || version != _version || page is null) return;
                document = page.Items[0];
            }
            if (document is not null)
            {
                if (!Enum.IsDefined(document.Kind)) throw new ArgumentOutOfRangeException(nameof(Source));
                if (document.Kind == DocumentKind.Text && document.Text?.Length > MaxTextCharacters) throw new InvalidOperationException("Document text limit exceeded.");
                if (document.Kind != DocumentKind.Text && SanitizeResource(document.Url) is null) throw new InvalidOperationException("Document resource URL is not allowed.");
            }
            _document = document;
            _zoom = 100;
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { if (!_disposed && version == _version) { _error = true; await LoadFailed.InvokeAsync(error); } }
        finally { if (!_disposed && version == _version) { _loading = false; StateHasChanged(); } }
    }

    private static string? SanitizeResource(string? value)
    {
        string? safe = UrlSafety.Sanitize(value);
        if (safe is null) return null;
        if (Uri.TryCreate(safe, UriKind.Absolute, out var uri) && uri.Scheme is not ("http" or "https")) return null;
        return safe;
    }
    private void ChangeZoom(int change) => _zoom = Math.Clamp(_zoom + change, 50, 200);
    private void OnResourceError() => _error = true;
    /// <inheritdoc />
    public void Dispose() { _disposed = true; _requests.Dispose(); }
}
