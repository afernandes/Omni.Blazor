using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Load roots and children in server order. Include matching ancestors and supply HasChildren for the filtered tree.</summary>
    [Parameter] public Func<TreeGridPageRequest, CancellationToken, ValueTask<OmniItemsPage<TItem>>>? QueryProvider { get; set; }

    /// <summary>Capture the current criteria independently of paging, expansion or scrolling.</summary>
    public TreeGridQuery CaptureQuery() => new(_query, _logic, _criteria.Select(CopyGroup).ToArray(),
        _sorts.ToArray(), _groups.ToArray());

    /// <summary>Bind one query snapshot to the existing paged CSV, XLSX and reporting pipelines.</summary>
    public OmniItemsProvider<TreeGridExportRow<TItem>> BindExport(
        Func<TreeGridPageRequest, CancellationToken, ValueTask<OmniItemsPage<TreeGridExportRow<TItem>>>> provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var snapshot = CaptureQuery();
        return (page, token) => provider(new(snapshot, null, page.Skip, page.Take, true), token);
    }

    private CancellationTokenSource? _rootRequest;
    private readonly List<TItem> _remoteRoots = [];
    private int? _rootTotal;
    private bool _rootPending;
    private bool _rootFailed;
    private bool MoreRoots => _remoteRoots.Count < _rootTotal && _remoteRoots.Count < Math.Clamp(MaxVisibleRows, 1, 100000);

    private void ResetRoots()
    {
        var previous = _rootRequest;
        _rootRequest = null;
        _rootFailed = false;
        _rootPending = QueryProvider is not null && !IsDisposed;
        _rootTotal = null;
        _remoteRoots.Clear();
        previous?.Cancel();
        if (_rootPending) _hierarchy.ResetData(null, ExpandedKeys, InitiallyExpanded);
    }

    private ValueTask<OmniItemsPage<TItem>> FetchChildren(TItem parent, OmniItemsRequest request, CancellationToken token)
        => QueryProvider!(new(CaptureQuery(), _hierarchy.GetKey(parent), request.Skip, request.Take), token);

    /// <summary>Append one root page without invalidating the child cache. Retry a failed page at the same offset.</summary>
    public async Task LoadMoreRootsAsync(CancellationToken cancellationToken = default)
    {
        if (QueryProvider is not { } provider || IsDisposed || _rootRequest is not null ||
            (!_rootPending && !_rootFailed && !MoreRoots)) return;
        _rootPending = _rootFailed = false;
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _rootRequest = source;
        int skip = _remoteRoots.Count;
        int take = Math.Min(Math.Clamp(ChildrenPageSize, 1, 1000), Math.Clamp(MaxVisibleRows, 1, 100000) - skip);
        StateHasChanged();
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var page = await provider(new(CaptureQuery(), null, skip, take), source.Token);
            source.Token.ThrowIfCancellationRequested();
            if (_rootRequest != source || IsDisposed) return;
            if (page.TotalCount < skip || (_rootTotal.HasValue && page.TotalCount != _rootTotal) ||
                page.Items.Count > Math.Min(take, page.TotalCount - skip) ||
                (page.Items.Count == 0 && skip < page.TotalCount))
                throw new InvalidOperationException("Invalid root page.");
            var keys = _remoteRoots.Select(_hierarchy.GetKey).ToHashSet();
            if (page.Items.Any(item => item is null || !keys.Add(_hierarchy.GetKey(item))))
                throw new InvalidOperationException("Duplicate or missing root.");
            _rootTotal = page.TotalCount;
            _remoteRoots.AddRange(page.Items);
            if (skip == 0) _hierarchy.ResetData(_remoteRoots, ExpandedKeys, InitiallyExpanded);
            else _hierarchy.UpdateItems(_remoteRoots);
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested)
        {
            if (_rootRequest == source) _rootFailed = true;
        }
        catch (Exception error)
        {
            if (_rootRequest != source || IsDisposed) return;
            _rootFailed = true;
            await NotifyLoadFailedAsync(error);
        }
        finally
        {
            if (_rootRequest == source)
            {
                _rootRequest = null;
                if (!IsDisposed) StateHasChanged();
            }
        }
    }
}
