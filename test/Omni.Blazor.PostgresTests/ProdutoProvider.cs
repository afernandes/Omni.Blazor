using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Omni.Blazor.Models;

namespace Omni.Blazor.PostgresTests;

internal sealed class ProdutoProvider(DbContext db)
{
    internal static readonly DataFilterSchema<Produto> Schema = DataFilterSchema<Produto>.Create(builder => builder
        .Field(x => x.Id)
        .Field(x => x.Categoria)
        .Field(x => x.Preco, f => f.Operators(FilterOperator.Equals, FilterOperator.Between))
        .Field(x => x.Ativo)
        .Field(x => x.Data));

    private static readonly Dictionary<string, Expression<Func<Produto, object?>>> Sorts = new()
    {
        [nameof(Produto.Categoria)] = x => x.Categoria,
        [nameof(Produto.Preco)] = x => x.Preco
    };

    internal async ValueTask<GridLoadResult<Produto>> LoadAsync(GridState<Produto> state, CancellationToken token)
    {
        if (state.Skip < 0 || state.Top is < 1 or > 500) throw new ArgumentOutOfRangeException(nameof(state));
        if (state.GroupBy.Count > 0 && !state.GroupBy.SequenceEqual([nameof(Produto.Categoria)]))
            throw new NotSupportedException("Only category groups are supported by this example.");

        var query = db.Database.SqlQueryRaw<Produto>("SELECT * FROM pg_temp.produtos").ApplyGridFilters(state, Schema);
        if (!string.IsNullOrWhiteSpace(state.Search))
        {
            string term = state.Search.Trim();
            query = query.Where(x => x.Categoria.Contains(term));
        }

        var ordered = query.ApplyGridSort(state, Sorts, x => x.Id);
        var totals = await query.GroupBy(x => 1).Select(g => new { Count = g.Count(), Sum = g.Sum(x => x.Preco) })
            .SingleOrDefaultAsync(token);
        var items = await ordered.Skip(state.Skip).Take(state.Top).ToListAsync(token);
        List<GroupResult<Produto>>? groups = null;
        if (state.GroupBy.Count > 0)
        {
            var categories = items.Select(x => x.Categoria).Distinct().ToArray();
            var summary = await query.Where(x => categories.Contains(x.Categoria)).GroupBy(x => x.Categoria)
                .Select(g => new { g.Key, Count = g.Count(), Sum = g.Sum(x => x.Preco) })
                .ToDictionaryAsync(x => x.Key, token);
            groups = items.GroupBy(x => x.Categoria).Select(group =>
                new GroupResult<Produto>(nameof(Produto.Categoria), group.Key, group.ToArray(),
                    Aggregates: new Dictionary<string, object?> { [nameof(Produto.Preco)] = summary[group.Key].Sum })
                { TotalCount = summary[group.Key].Count }).ToList();
        }

        return new(items, totals?.Count ?? 0, groups,
            new Dictionary<string, object?> { [nameof(Produto.Preco)] = totals?.Sum ?? 0m });
    }
}
