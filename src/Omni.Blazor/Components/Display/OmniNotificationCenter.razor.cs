using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniNotificationCenter
{
    /// <summary>Loads one chronological page, newest first. Required in the default mode.</summary>
    [Parameter] public OmniItemsProvider<NotificationItem>? ItemsProvider { get; set; }

    /// <summary>Displays expandable categories instead of the global chronological list.</summary>
    [Parameter] public bool Grouped { get; set; }

    /// <summary>Shows a semantic edge on error notifications. The icon and severity label remain visible independently.</summary>
    [Parameter] public bool ShowSeverityBorder { get; set; } = true;

    /// <summary>Loads ordered categories with unread counts across all pages.</summary>
    [Parameter] public Func<CancellationToken, ValueTask<IReadOnlyList<NotificationGroup>>>? GroupsProvider { get; set; }

    /// <summary>Loads a page within one group, newest first.</summary>
    [Parameter] public Func<string, OmniItemsRequest, CancellationToken, ValueTask<OmniItemsPage<NotificationItem>>>? GroupItemsProvider { get; set; }

    /// <summary>Preferred expanded group when opening the center. Defaults to the first available group.</summary>
    [Parameter] public string? SelectedGroupId { get; set; }

    /// <summary>Reports selection changes for restoring the last open category.</summary>
    [Parameter] public EventCallback<string?> SelectedGroupIdChanged { get; set; }

    /// <summary>Acknowledges the specified notification IDs.</summary>
    [Parameter] public Func<IReadOnlyList<string>, CancellationToken, ValueTask>? MarkRead { get; set; }

    /// <summary>Acknowledges all items in a group, including unloaded pages.</summary>
    [Parameter] public Func<string, CancellationToken, ValueTask>? MarkGroupRead { get; set; }

    /// <summary>Executes a command by notification ID and action ID. Links use native navigation.</summary>
    [Parameter] public Func<string, string, CancellationToken, ValueTask>? ExecuteAction { get; set; }

    /// <summary>Maximum notifications per page, from 1 to 100. Default 20.</summary>
    [Parameter] public int PageSize { get; set; } = 20;

    /// <summary>Inbox heading and accessible label.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Reports provider and command errors without exposing backend messages in the UI.</summary>
    [Parameter] public EventCallback<Exception> OperationFailed { get; set; }

    [Inject] private ILogger<OmniNotificationCenter> Logger { get; set; } = default!;

    private readonly CancellationTokenSource _lifetime = new();
    private CancellationTokenSource? _request;
    private IReadOnlyList<NotificationGroup> _groups = [];
    private IReadOnlyList<NotificationItem> _items = [];
    private string? _groupId, _menuId, _busyItem, _feedbackItem, _feedback, _failedAction;
    private string? _runningAction;
    private bool _loading, _loadError, _mutation, _failed, _disposed;
    private int _page, _total;
    private long _configuration;
    private string RootCss => CssBuilder.Default("omni-notification-center").AddClass(Class).Build();
    private string Heading => Title ?? Texts.NotificationsTitle;
    private static string? SafeHref(string? value) => UrlSafety.Sanitize(value);

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RegisterParameter<object>(nameof(ItemsProvider))
            .WithParameter(() => (Grouped, ItemsProvider, GroupsProvider, GroupItemsProvider, PageSize))
            .WithChangeHandler(async () =>
            {
                if (PageSize is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(PageSize));
                if (Grouped ? GroupsProvider is null || GroupItemsProvider is null : ItemsProvider is null)
                    throw new InvalidOperationException("Configure the providers required by the notification center mode.");

                _groups = [];
                _groupId = SelectedGroupId;
                ResetPage();
                await ReloadAsync();
            }).Attach();
        RegisterParameter<string?>(nameof(SelectedGroupId))
            .WithParameter(() => SelectedGroupId)
            .WithChangeHandler(async args =>
            {
                if (Grouped && args.LastValue != args.Value && args.Value != _groupId)
                    await SelectGroupAsync(args.Value, false);
            }).Attach();
    }

    private void ResetPage()
    {
        // A command may finish after a group switch, even when both groups reuse an item ID.
        _configuration++;
        _page = _total = 0;
        _items = [];
        _menuId = _feedback = _failedAction = null;
    }

    /// <summary>Refreshes the active page and group counts. A newer request supersedes an older one.</summary>
    public Task ReloadAsync(CancellationToken cancellationToken = default) => LoadAsync(true, cancellationToken);

    private async Task LoadAsync(bool refreshGroups, CancellationToken cancellationToken = default)
    {
        if (_disposed || cancellationToken.IsCancellationRequested) return;
        using var request = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token, cancellationToken);
        var previous = _request;
        _request = request;
        var token = request.Token;
        try
        {
            if (previous is not null) CancelSafely(previous);
            // A cancellation callback may dispose this instance or start a newer load.
            token.ThrowIfCancellationRequested();
            _loading = true;
            _loadError = false;
            StateHasChanged();
            if (Grouped && refreshGroups)
            {
                var groups = await GroupsProvider!(token);
                token.ThrowIfCancellationRequested();
                if (groups.Any(g => string.IsNullOrWhiteSpace(g.Id) || g.UnreadCount < 0) ||
                    groups.DistinctBy(g => g.Id).Count() != groups.Count)
                    throw new InvalidOperationException("Notification groups require unique IDs and nonnegative counts.");
                _groups = groups.ToArray();
                if (!_groups.Any(g => g.Id == _groupId))
                {
                    _groupId = _groups.FirstOrDefault()?.Id;
                    ResetPage();
                    await SelectedGroupIdChanged.InvokeAsync(_groupId);
                    token.ThrowIfCancellationRequested();
                }
            }
            if (Grouped && _groupId is null) return;
            while (true)
            {
                OmniItemsRequest query = new(null, checked(_page * PageSize), PageSize);
                var result = Grouped
                    ? await GroupItemsProvider!(_groupId!, query, token)
                    : await ItemsProvider!(query, token);
                token.ThrowIfCancellationRequested();
                var items = result.Items.Take(query.Take).ToArray();
                if (items.Any(x => string.IsNullOrWhiteSpace(x.Id)) ||
                    items.DistinctBy(x => x.Id).Count() != items.Length)
                    throw new InvalidOperationException("Notification IDs must be nonempty and unique within a page.");
                int total = Math.Max(result.TotalCount, items.Length == 0 ? 0 : checked(query.Skip + items.Length));
                var lastPage = Math.Max(0, total - 1) / PageSize;
                if (_page > lastPage)
                {
                    _page = lastPage;
                    continue;
                }
                _items = items;
                _total = total;
                break;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error) when (!token.IsCancellationRequested)
        {
            _loadError = true;
            await OperationFailed.InvokeAsync(error);
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        finally
        {
            if (ReferenceEquals(_request, request))
            {
                _request = null;
                _loading = false;
                if (!_disposed) StateHasChanged();
            }
        }
    }

    private async Task SelectGroupAsync(string? id, bool notify)
    {
        _groupId = _groups.Any(g => g.Id == id) ? id : _groups.FirstOrDefault()?.Id;
        ResetPage();
        var loading = LoadAsync(false);
        if (notify) await SelectedGroupIdChanged.InvokeAsync(_groupId);
        await loading;
    }

    private async Task MovePageAsync(int delta)
    {
        if (_loading || _mutation) return;
        _page += delta;
        _items = [];
        _menuId = _feedback = _failedAction = null;
        await LoadAsync(false);
    }

    private Task MarkAsync(IReadOnlyList<string> ids, string? itemId = null) =>
        MutateAsync(itemId, null, token => MarkRead!(ids, token));

    private Task RunAsync(NotificationItem item, NotificationAction action) =>
        MutateAsync(item.Id, action, token => ExecuteAction!(item.Id, action.Id, token));

    private async Task MutateAsync(string? itemId, NotificationAction? action, Func<CancellationToken, ValueTask> operation)
    {
        if (_disposed || _mutation || _loading) return;
        var configuration = _configuration;
        _mutation = true;
        _busyItem = itemId;
        _runningAction = action?.Id;
        _menuId = _feedback = null;
        _failedAction = null;
        try
        {
            await operation(_lifetime.Token);
            if (_disposed || configuration != _configuration) return;
            _feedbackItem = itemId;
            _feedback = Texts.NotificationActionDone;
            _failed = false;
            await ReloadAsync();
        }
        catch (OperationCanceledException) when (_disposed) { }
        catch (Exception error)
        {
            if (_disposed || configuration != _configuration) return;
            _feedbackItem = itemId;
            _feedback = Texts.NotificationActionFailed;
            _failed = true;
            _failedAction = action?.Id;
            await OperationFailed.InvokeAsync(error);
        }
        finally
        {
            _busyItem = null;
            _runningAction = null;
            _mutation = false;
        }
    }

    private bool Available(NotificationAction action) =>
        action.Href is null ? ExecuteAction is not null : SafeHref(action.Href) is not null;

    private (string? Icon, string? Label) Appearance(NotificationItem item) => item.Severity switch
    {
        NotificationSeverity.Error => (item.Icon ?? "alert-circle", Texts.NotificationError),
        NotificationSeverity.Warning => (item.Icon ?? "alert-triangle", Texts.Warning),
        NotificationSeverity.Success => (item.Icon ?? "check-circle", Texts.NotificationSuccess),
        NotificationSeverity.Info => (item.Icon ?? "info", Texts.NotificationInfo),
        _ => (item.Icon, null)
    };

    private void CancelSafely(CancellationTokenSource source)
    {
        try { source.Cancel(); }
        catch (AggregateException error)
        {
            Logger.LogWarning(error, "A notification provider failed during cancellation.");
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { CancelSafely(_lifetime); }
        finally { _lifetime.Dispose(); }
    }
}
