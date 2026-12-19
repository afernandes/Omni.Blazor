using Microsoft.Data.Sqlite;
using Omni.Blazor.Models;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class ConcurrentWrites
{
    internal static async Task RunAsync()
    {
        for (var round = 0; round < 10; round++)
        {
            await RaceAsync(true);
            await RaceAsync(false);
        }
        Console.WriteLine("Concurrency: 10 duplicate races and 10 version conflicts, one commit per pair.");
    }

    private static async Task RaceAsync(bool duplicate)
    {
        using var database = new TrialDatabase();
        using var left = database.Open();
        using var right = database.Open();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new Mutation(Guid.NewGuid(), DataGridFormOperation.Edit, 1,
            new RecoveryRow { Id = 1, Version = 1, Name = "Left" });
        var second = duplicate ? first : first with
        {
            Id = Guid.NewGuid(),
            Item = new RecoveryRow { Id = 1, Version = 1, Name = "Right" }
        };

        async Task<(bool Applied, RecoveryRow? Existing)> SubmitAsync(SqliteConnection connection, Mutation mutation)
        {
            await start.Task.ConfigureAwait(false);
            return TrialDatabase.Save(connection, mutation);
        }

        var a = SubmitAsync(left, first);
        var b = SubmitAsync(right, second);
        start.SetResult();
        var results = await Task.WhenAll(a, b);
        var winner = results[0].Applied ? first : second;
        var loser = results[0].Applied ? second : first;
        var other = results[0].Applied ? results[1] : results[0];
        var current = database.Current();
        if (results[0].Applied == results[1].Applied || current.Version != 2 ||
            current.Name != winner.Item.Name || database.Receipt(winner.Id)?.Name != current.Name ||
            (duplicate && (other.Existing?.Version != 2 || other.Existing.Name != current.Name)) ||
            (!duplicate && (other.Existing is not null || database.Receipt(loser.Id) is not null)))
            throw new InvalidOperationException("Unexpected receipt or conflicting version.");
    }
}
