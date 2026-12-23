using Microsoft.EntityFrameworkCore;
using Omni.Blazor.Models;

namespace Omni.Blazor.PostgresTests;

public sealed class GridPostgresTests
{
    private static string? Connection => Environment.GetEnvironmentVariable("OMNI_TEST_POSTGRES");
    public static bool Configured => !string.IsNullOrWhiteSpace(Connection);

    [Fact(Skip = "Set OMNI_TEST_POSTGRES for PostgreSQL integration.", SkipUnless = nameof(Configured))]
    public async Task LoadAsync_CancelledRead_ConnectionRemainsUsable()
    {
        var token = TestContext.Current.CancellationToken;
        await using var db = new DbContext(new DbContextOptionsBuilder().UseNpgsql(Connection).Options);
        await db.Database.OpenConnectionAsync(token);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TABLE produtos ON COMMIT DROP AS
            SELECT i AS "Id", 'A' AS "Categoria", 1::numeric AS "Preco", true AS "Ativo", CURRENT_DATE AS "Data"
            FROM generate_series(1, 501) i
            """, token);
        var provider = new ProdutoProvider(db);
        using var cancelled = CancellationTokenSource.CreateLinkedTokenSource(token);
        await cancelled.CancelAsync();
        var query = GridState<Produto>.Empty with { Skip = 500, Top = 25 };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await provider.LoadAsync(query, cancelled.Token));
        var page = await provider.LoadAsync(query, token);
        Assert.Equal(501, page.TotalCount);
        Assert.Equal(501, Assert.Single(page.Items).Id);
    }

    [Fact(Skip = "Set OMNI_TEST_POSTGRES for PostgreSQL integration.", SkipUnless = nameof(Configured))]
    public async Task CommitAsync_ConcurrentUpdate_RollsBackBatchAndReconcilesRetry()
    {
        var token = TestContext.Current.CancellationToken;
        var options = new DbContextOptionsBuilder().UseNpgsql(Connection).Options;
        await using var writer = new DbContext(options);
        await using var other = new DbContext(options);
        // Only a generated identifier enters SQL. Values are passed as parameters.
        string table = "omni_grid_" + Guid.NewGuid().ToString("N");
        var create = $"CREATE TABLE {table} (id int PRIMARY KEY, quantity int, revision int, operation uuid)";
        var insert = $"INSERT INTO {table} VALUES (1,0,0,NULL),(2,0,0,NULL)";
        var drop = $"DROP TABLE {table}";
        var selectOperations = $"SELECT operation FROM {table}";
        await writer.Database.ExecuteSqlRawAsync(create, token);
        try
        {
            await writer.Database.ExecuteSqlRawAsync(insert, token);
            var update = "UPDATE " + table +
                " SET quantity={0}, revision=revision+1, operation={1} WHERE id={2} AND revision={3}";
            var id = Guid.NewGuid();
            await using (var tx = await writer.Database.BeginTransactionAsync(token))
            {
                Assert.Equal(1, await writer.Database.ExecuteSqlRawAsync(update, [42, id, 1, 0], token));
                Assert.Equal(1, await other.Database.ExecuteSqlRawAsync(update, [7, Guid.NewGuid(), 2, 0], token));
                Assert.Equal(0, await writer.Database.ExecuteSqlRawAsync(update, [43, id, 2, 0], token));
                await tx.RollbackAsync(token);
            }
            var read = "SELECT quantity FROM " + table + " ORDER BY id";
            var rollback = await other.Database.SqlQueryRaw<int>(read).ToArrayAsync(token);
            Assert.Equal([0, 7], rollback);
            await using (var retry = await writer.Database.BeginTransactionAsync(token))
            {
                Assert.Equal(1, await writer.Database.ExecuteSqlRawAsync(update, [42, id, 1, 0], token));
                Assert.Equal(1, await writer.Database.ExecuteSqlRawAsync(update, [43, id, 2, 1], token));
                await retry.CommitAsync(token);
            }
            var operations = await other.Database.SqlQueryRaw<Guid>(selectOperations).ToArrayAsync(token);
            Assert.Equal([id, id], operations);
            Assert.Equal(0, await other.Database.ExecuteSqlRawAsync(update, [99, id, 2, 1], token));
            var committed = await other.Database.SqlQueryRaw<int>(read).ToArrayAsync(token);
            Assert.Equal([42, 43], committed);
        }
        finally
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await writer.Database.ExecuteSqlRawAsync(drop, cleanup.Token);
        }
    }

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
