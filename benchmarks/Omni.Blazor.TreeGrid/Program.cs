using System.Diagnostics;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Data.Sqlite;
using Omni.Blazor;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

await using var context = new BunitContext();
context.Services.AddOmniComponents();
context.JSInterop.Mode = JSRuntimeMode.Loose;

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

RenderFragment columns = builder =>
{
    for (int i = 0; i < 8; i++)
    {
        int shift = i;
        builder.OpenComponent<OmniTreeGridColumn<Entry>>(0);
        builder.AddAttribute(1, "Title", $"G{i}");
        builder.AddAttribute(2, "Property", (Func<Entry, object>)(entry => (entry.Id >> shift) & 1));
        builder.CloseComponent();
    }
};

foreach (int size in new[] { 10000, 50000 })
{
    var roots = Enumerable.Range(0, size / 10).Select(i => new Entry(i * 10, 0)).ToArray();
    var grid = context.Render<OmniTreeGrid<Entry>>(p => p.Add(g => g.Items, roots)
        .Add(g => g.Children, x => x.Id % 10 == 0 ? Enumerable.Range(1, 9).Select(i => new Entry(x.Id + i, 0)) : [])
        .Add(g => g.InitiallyExpanded, _ => true).Add(g => g.Columns, columns)
        .Add(g => g.Virtualize, true).Add(g => g.MaxVisibleRows, size));
    Require(grid.Instance.VisibleRowCount == size, "Local hierarchy truncated");
    foreach (int levels in new[] { 0, 8 })
    {
        if (levels > 0)
            Require(await grid.InvokeAsync(() => grid.Instance.GroupByColumns(Enumerable.Range(0, levels).Select(i => $"G{i}").ToArray())), "Grouping failed");
        var times = new List<double>();
        for (int i = -2; i < 9; i++)
        {
            var start = Stopwatch.GetTimestamp();
            grid.Render(p => p.Add(g => g.Items, roots.ToArray()));
            if (i >= 0) times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            Require(grid.Instance.VisibleRowCount == size, "Refresh truncated");
        }
        Console.WriteLine($"Local {size} groups {levels} rendered {grid.FindAll(".omni-tree-grid-row").Count} median {times.Order().ElementAt(4):F2} ms");
    }
}

string connection = $"Data Source=tree-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
using var db = new SqliteConnection(connection);
using var peer = new SqliteConnection(connection);
db.Open();
peer.Open();
using var setup = db.CreateCommand();
setup.CommandText = """
    CREATE TABLE nodes(id INTEGER PRIMARY KEY, parent INTEGER, revision INTEGER NOT NULL DEFAULT 0);
    WITH RECURSIVE seq(i) AS (SELECT 1 UNION ALL SELECT i+1 FROM seq WHERE i<1000000)
    INSERT INTO nodes(id,parent) SELECT i, CASE WHEN i%10!=1 THEN i-((i-1)%10) END FROM seq;
    CREATE INDEX branches ON nodes(parent,id);
    CREATE TABLE operations(id TEXT PRIMARY KEY);
    """;
setup.ExecuteNonQuery();

foreach (int size in new[] { 100000, 1000000 })
{
    int calls = 0;
    ValueTask<OmniItemsPage<Entry>> Load(TreeGridPageRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        calls++;
        using var cmd = db.CreateCommand();
        cmd.Parameters.AddWithValue("$parent", request.ParentKey ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$size", size);
        cmd.Parameters.AddWithValue("$skip", request.Skip);
        cmd.Parameters.AddWithValue("$take", request.Take);
        cmd.CommandText = "SELECT COUNT(*) FROM nodes WHERE parent IS $parent AND id <= $size";
        int count = Convert.ToInt32(cmd.ExecuteScalar());
        cmd.CommandText = "SELECT id,revision FROM nodes WHERE parent IS $parent AND id <= $size ORDER BY id LIMIT $take OFFSET $skip";
        using var reader = cmd.ExecuteReader();
        var entries = new List<Entry>();
        while (reader.Read()) entries.Add(new(reader.GetInt64(0), reader.GetInt64(1)));
        return ValueTask.FromResult(new OmniItemsPage<Entry>(entries, count));
    }

    var start = Stopwatch.GetTimestamp();
    var grid = context.Render<OmniTreeGrid<Entry>>(p => p.Add(g => g.QueryProvider, Load)
        .Add(g => g.KeySelector, x => x.Id).Add(g => g.HasChildren, x => x.Id % 10 == 1)
        .Add(g => g.Virtualize, true).Add(g => g.ChildrenPageSize, 100).Add(g => g.Columns, columns));
    await grid.InvokeAsync(() => grid.Instance.LoadMoreRootsAsync());
    await grid.InvokeAsync(() => grid.Instance.ExpandAsync(new Entry(1, 0)));
    Require(grid.Instance.VisibleRowCount == 209 && calls == 3, "Paging failed");
    Console.WriteLine($"SQLite {size} two root pages and children {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F2} ms");
}

TreeGridCommitResult<Entry> Write(TreeGridCommit<Entry> request)
{
    using var tx = db.BeginTransaction();
    using var cmd = db.CreateCommand();
    cmd.Transaction = tx;
    cmd.CommandText = "INSERT OR IGNORE INTO operations VALUES ($id)";
    cmd.Parameters.AddWithValue("$id", request.OperationId.ToString());
    if (cmd.ExecuteNonQuery() == 0) return new(TreeGridCommitStatus.Committed);
    cmd.CommandText = "UPDATE nodes SET revision=revision+1 WHERE id=$id AND revision=$revision";
    cmd.Parameters.AddWithValue("$revision", 0);
    foreach (var row in request.Items)
    {
        cmd.Parameters["$id"].Value = row.Id;
        cmd.Parameters["$revision"].Value = request.Versions[row.Id];
        if (cmd.ExecuteNonQuery() != 1) return new(TreeGridCommitStatus.Conflict);
    }
    tx.Commit();
    return new(TreeGridCommitStatus.Committed);
}

var batch = Enumerable.Range(1, 1000).Select(i => new Entry(i, 0)).ToArray();
var versions = batch.ToDictionary(row => (object)row.Id, row => (object)row.Revision);
var request = new TreeGridCommit<Entry>(Guid.NewGuid(), batch, versions);
using var concurrent = peer.CreateCommand();
concurrent.CommandText = "UPDATE nodes SET revision=1 WHERE id=1000";
concurrent.ExecuteNonQuery();
Require(Write(request).Status == TreeGridCommitStatus.Conflict, "Missed stale revision");
setup.CommandText = "SELECT SUM(revision) FROM nodes WHERE id<=1000";
Require(Convert.ToInt64(setup.ExecuteScalar()) == 1, "Partial write");
versions[1000L] = 1L;
request = request with { OperationId = Guid.NewGuid() };
var clock = Stopwatch.GetTimestamp();
Require(Write(request).Status == TreeGridCommitStatus.Committed, "Commit failed");
Console.WriteLine($"SQLite transaction 1000 rows {Stopwatch.GetElapsedTime(clock).TotalMilliseconds:F2} ms");
Require(Write(request).Status == TreeGridCommitStatus.Committed && Convert.ToInt64(setup.ExecuteScalar()) == 1001, "Replay changed data");
Console.WriteLine("Conflict, rollback and idempotent replay verified.");
