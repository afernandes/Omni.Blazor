using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class GridCatalogExample
{
    private static readonly CatalogEntry[] Items =
    [
        new("Bebidas", "Serra", "Café"),
        new("Bebidas", "Vale", "Chá"),
        new("Frutas", "Vale", "Pera"),
        new("Frutas", "Vale", "Maçã")
    ];

    private static readonly DataFilterSchema<CatalogEntry> Schema = DataFilterSchema<CatalogEntry>.Create(b =>
        b.Field(x => x.Categoria).Field(x => x.Fornecedor).Field(x => x.Produto));

    private static readonly DataGridViewState Initial = new([], [], [], [new("Categoria"), new("Fornecedor")]);

    private static ValueTask<GridLoadResult<CatalogEntry>> LoadAsync(GridState<CatalogEntry> state, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var rows = Items.AsQueryable().ApplyGridFilters(state, Schema).ToArray();
        var loaded = new List<CatalogEntry>();
        GroupResult<CatalogEntry>[] Level(IEnumerable<CatalogEntry> source, string[] parents)
        {
            var property = state.GroupBy[parents.Length];
            return source.GroupBy(row => property == "Categoria" ? row.Categoria : row.Fornecedor).Select(group =>
            {
                string[] path = [.. parents, group.Key];
                bool expanded = state.ExpandedGroupPaths.Any(keys => keys.SequenceEqual(path));
                bool leaf = path.Length == state.GroupBy.Count;
                var entries = expanded && leaf ? group.ToArray() : [];
                loaded.AddRange(entries);
                return new GroupResult<CatalogEntry>(property, group.Key, entries,
                    expanded && !leaf ? Level(group, path) : null)
                { Deferred = !expanded, TotalCount = group.Count() };
            }).ToArray();
        }
        var groups = state.GroupBy.Count == 0 ? null : Level(rows, []);
        return ValueTask.FromResult(new GridLoadResult<CatalogEntry>(groups is null ? rows : loaded, rows.Length, groups));
    }
}
