using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed record LookupOption<TItem, TValue>(TValue Key, TItem? Item) where TItem : class
{
    internal static OptionSearch<LookupOption<TItem, TValue>>? ProjectSearch(OptionSearch<TItem>? search) =>
        search is null ? null : new()
        {
            Mode = search.Mode,
            MatchCase = search.MatchCase,
            MatchAccents = search.MatchAccents,
            HighlightMatches = search.HighlightMatches,
            Relevance = search.Relevance is { } score
                ? (option, term) => option.Item is { } item ? score(item, term) : int.MinValue
                : null,
            Fields = search.Fields is { } fields ? option => option.Item is { } item ? fields(item) : [] : null
        };

    internal static async ValueTask<OmniItemsPage<LookupOption<TItem, TValue>>> LoadOptionsAsync(
        OmniItemsProvider<TItem> provider, Func<TItem, LookupOption<TItem, TValue>> project,
        OmniItemsRequest request, CancellationToken token)
    {
        var page = await provider(request, token);
        token.ThrowIfCancellationRequested();
        return new(page.Items.Take(request.Take).Select(project).ToArray(), page.TotalCount);
    }

    internal static async ValueTask<IReadOnlyList<LookupOption<TItem, TValue>>> ResolveOptionsAsync(
        Func<IReadOnlyList<TValue>, CancellationToken, ValueTask<IReadOnlyList<TItem>>> resolve,
        Func<TItem, LookupOption<TItem, TValue>> project,
        IReadOnlyList<LookupOption<TItem, TValue>> keys, CancellationToken token)
    {
        var items = await resolve(keys.Select(option => option.Key).ToArray(), token);
        token.ThrowIfCancellationRequested();
        return items.Select(project).ToArray();
    }
}
