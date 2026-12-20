using Microsoft.EntityFrameworkCore;
using Omni.Blazor.Models;

namespace Omni.Blazor.PostgresTests;

public sealed class GridPostgresTests
{
    private static string? Connection => Environment.GetEnvironmentVariable("OMNI_TEST_POSTGRES");
    public static bool Configured => !string.IsNullOrWhiteSpace(Connection);

    [Fact(Skip = "Set OMNI_TEST_POSTGRES for PostgreSQL integration.", SkipUnless = nameof(Configured))]
    public async Task LoadAsync_CombinedFiltersAndTies_PagesWithStableKeysAndFullTotals()
    {
        var token = TestContext.Current.CancellationToken;
        await using var db = new DbContext(new DbContextOptionsBuilder().UseNpgsql(Connection).Options);
        await db.Database.OpenConnectionAsync(token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TABLE produtos ON COMMIT DROP AS
            SELECT i AS "Id", CASE WHEN i % 2 = 0 THEN 'Café' ELSE 'Chá' END AS "Categoria",
                   (i % 10)::numeric AS "Preco", i % 3 <> 0 AS "Ativo", DATE '2026-12-20' AS "Data"
            FROM generate_series(1, 50000) i
            """, token);
        GridDataProvider<Produto> load = new ProdutoProvider(db).LoadAsync;
        var state = new GridState<Produto>(0, 25, "Caf",
            [new("Categoria", SortDirection.Ascending), new("Preco", SortDirection.Descending)],
            [new("Preco", FilterOperator.Between, 2m, 6m), new("Data", FilterOperator.Equals, new DateTime(2026, 12, 20))],
            ["Categoria"])
        {
            AdvancedFilter = ProdutoProvider.Schema.Query(q => q.Condition(x => x.Ativo, FilterOperator.Equals, false))
        };

        var distinct = await load(state with
        {
            Filters = [new("Preco", FilterOperator.Equals, null) { Values = [2m, 6m] }]
        }, token);
        Assert.Equal(Enumerable.Range(1, 50000).Count(i => i % 6 == 0 && i % 10 is 2 or 6), distinct.TotalCount);
        Assert.All(distinct.Items, item => Assert.True(item.Preco is 2m or 6m));

        var first = await load(state, token);
        var second = await load(state with { Skip = 25 }, token);
        var expected = Enumerable.Range(1, 50000).Where(i => i % 6 == 0 && i % 10 is >= 2 and <= 6)
            .OrderByDescending(i => i % 10).ThenBy(i => i).ToArray();
        Assert.Equal(expected.Length, first.TotalCount);
        Assert.Equal(expected.Take(50), first.Items.Concat(second.Items).Select(x => x.Id));
        foreach (var page in new[] { first, second })
        {
            var group = Assert.Single(page.Groups!);
            Assert.Equal("Café", group.Key);
            Assert.Equal(expected.Length, group.TotalCount);
            Assert.Equal(expected.Sum(i => (decimal)(i % 10)), group.Aggregates!["Preco"]);
            Assert.Equal(group.Aggregates["Preco"], page.Aggregates!["Preco"]);
        }

        await db.Database.ExecuteSqlRawAsync("DELETE FROM pg_temp.produtos WHERE \"Id\" > 30", token);
        var stale = await load(state with { Skip = 25 }, token);
        Assert.Empty(stale.Items);
        Assert.Equal(expected.Count(i => i <= 30), stale.TotalCount);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await load(state, cancelled.Token));
    }

    [Fact]
    public void ApplyGridSort_UnknownRepeatedOrMissingDirection_RejectsRequest()
    {
        var query = Array.Empty<Produto>().AsQueryable();
        var fields = new Dictionary<string, System.Linq.Expressions.Expression<Func<Produto, object?>>>
        {
            ["Preco"] = x => x.Preco
        };
        foreach (var sorts in new SortDescriptor[][]
        {
            [new("Unknown", SortDirection.Ascending)],
            [new("Preco", SortDirection.None)],
            [new("Preco", SortDirection.Ascending), new("Preco", SortDirection.Descending)]
        })
        {
            var state = GridState<Produto>.Empty with { Sort = sorts };
            Assert.Throws<InvalidOperationException>(() => query.ApplyGridSort(state, fields, x => x.Id));
        }
    }

    [Fact]
    public void ApplyGridFilters_InvalidInput_RejectsUnknownFieldsAndRounding()
    {
        var query = Array.Empty<Produto>().AsQueryable();
        foreach (var filter in new FilterDescriptor[]
        {
            new("Id", FilterOperator.Equals, 1.5m),
            new("Unknown", FilterOperator.Equals, 1m),
            new("Preco", FilterOperator.Contains, "2"),
            new("Preco", FilterOperator.Between, 2m)
        })
        {
            var state = GridState<Produto>.Empty with { Filters = [filter] };
            Assert.Throws<InvalidOperationException>(() => query.ApplyGridFilters(state, ProdutoProvider.Schema));
        }
    }
}
