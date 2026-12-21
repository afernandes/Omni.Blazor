using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    private void ConfigureHierarchy()
        => _hierarchy.Configure(
            KeySelector,
            Children,
            HasChildren,
            ChildrenProvider,
            MaxChildrenPerNode,
            MaxCachedNodes,
            MaxCachedItems,
            MaxVisibleRows,
            MaxDepth,
            MaxConcurrentLoads);

    private Task DisableHierarchyAsync()
    {
        if (!_hierarchyConfigured) return Task.CompletedTask;
        _hierarchy.Configure(null, null, null, null, 1, 1, 1, 1, 1, 1);
        _hierarchy.ResetData(null, null, null);
        _hierarchyConfigured = false;
        _focusedHierarchyKey = null;
        return Task.CompletedTask;
    }

    private async Task CollapseHierarchyItemAsync(TItem item)
    {
        _focusedHierarchyKey = _hierarchy.GetKey(item);
        await _hierarchy.CollapseAsync(item);
    }

    private async Task ToggleHierarchyItemAsync(TItem item, CancellationToken cancellationToken = default)
    {
        _focusedHierarchyKey = _hierarchy.GetKey(item);
        await _hierarchy.ToggleAsync(item, cancellationToken);
    }

    private async Task HandleHierarchyRowClickAsync(HierarchyRow<TItem> row)
    {
        _focusedHierarchyKey = row.Key;
        await HandleRowClick(row.Item);
    }

    private async Task HandleHierarchyRowDoubleClickAsync(HierarchyRow<TItem> row)
    {
        if (row.HasChildren) await ToggleHierarchyItemAsync(row.Item);
    }

    private async Task HandleHierarchyKeyDownAsync(HierarchyRow<TItem> row, KeyboardEventArgs args)
    {
        _focusedHierarchyKey = row.Key;
        switch (args.Key)
        {
            case "ArrowRight" when row.HasChildren && !_hierarchy.IsExpanded(row.Key):
                await _hierarchy.ExpandAsync(row.Item);
                break;
            case "ArrowLeft" when row.HasChildren && _hierarchy.IsExpanded(row.Key):
                await _hierarchy.CollapseAsync(row.Item);
                break;
            case " " when AllowMultiSelection:
                await OnRowSelectChangedAsync(row.Item, !IsSelectedRow(row.Item));
                break;
            case "Enter":
            case " ":
                await HandleRowClick(row.Item);
                break;
        }
    }

    private int HierarchyRowTabIndex(HierarchyRow<TItem> row)
        => Equals(_focusedHierarchyKey, row.Key) ? 0 : -1;

    private string? HierarchyExpandedAria(HierarchyRow<TItem> row)
        => row.HasChildren
            ? _hierarchy.IsExpanded(row.Key) ? "true" : "false"
            : null;

    private string? HierarchySelectedAria(TItem item)
        => AllowMultiSelection
            ? IsSelectedRow(item) ? "true" : "false"
            : null;

    private void EnsureHierarchyFocusKey()
    {
        if (HierarchyRows.Count == 0)
        {
            _focusedHierarchyKey = null;
            return;
        }

        if (_focusedHierarchyKey is not null)
        {
            foreach (var row in HierarchyRows)
            {
                if (Equals(row.Key, _focusedHierarchyKey)) return;
            }
        }
        _focusedHierarchyKey = HierarchyRows[0].Key;
    }

    private Task RetryHierarchyAsync(TItem item) => _hierarchy.RetryAsync(item);

    private static object HierarchyErrorRowKey(object key) => new HierarchyErrorKey(key);

    private async Task RefreshHierarchyAsync()
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        EnsureHierarchyFocusKey();
        await InvokeAsync(StateHasChanged);
    }

    private async Task NotifyHierarchyExpandedAsync(IReadOnlyCollection<object> snapshot)
    {
        ExpandedKeys = snapshot;
        _lastExpandedKeys = snapshot;
        if (ExpandedKeysChanged.HasDelegate)
            await ExpandedKeysChanged.InvokeAsync(snapshot);
    }

    private Task NotifyHierarchyLoadFailedAsync(Exception exception)
        => HierarchyLoadFailed.HasDelegate
            ? HierarchyLoadFailed.InvokeAsync(exception)
            : Task.CompletedTask;

    private async Task DispatchHierarchyAsync(Func<Task> action)
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        try
        {
            await InvokeAsync(action);
        }
        catch (ObjectDisposedException) when (Volatile.Read(ref _disposeState) != 0)
        {
        }
        catch (InvalidOperationException) when (Volatile.Read(ref _disposeState) != 0)
        {
        }
    }

    private void ObserveHierarchyTask(Task task)
        => ObserveTask(ObserveHierarchyTaskAsync(task), "OmniDataGrid.HierarchyLoad");

    private async Task ObserveHierarchyTaskAsync(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            if (Volatile.Read(ref _disposeState) != 0) return;
            try
            {
                await DispatchExceptionAsync(exception);
            }
            catch when (Volatile.Read(ref _disposeState) != 0)
            {
            }
        }
    }
}
