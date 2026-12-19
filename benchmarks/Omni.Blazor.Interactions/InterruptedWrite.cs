using System.Diagnostics;
using Omni.Blazor.Models;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class InterruptedWrite
{
    private const int BeforeCommit = 41;
    private const int AfterCommit = 42;

    private static Mutation Edit(Guid id) => new(id, DataGridFormOperation.Edit, 1,
        new RecoveryRow { Id = 1, Version = 1, Name = "Committed" });

    internal static void RunChild(Guid store, Guid operation, bool before)
    {
        using var database = new TrialDatabase(store);
        using var connection = database.Open();
        // Only the synthetic child exits. Bypass disposal to exercise recovery of the SQLite journal.
        var result = database.Save(connection, Edit(operation), before ? () => Environment.Exit(BeforeCommit) : null);
        if (result.Applied) Environment.Exit(AfterCommit);
        throw new InvalidOperationException("The trial write was not applied.");
    }

    internal static async Task VerifyAsync()
    {
        foreach (bool before in new[] { true, false })
        {
            var store = Guid.NewGuid();
            var operation = Guid.NewGuid();
            try
            {
                using var db = new TrialDatabase(store);
                using var child = Process.Start(new ProcessStartInfo("dotnet")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    ArgumentList =
                    {
                        typeof(InterruptedWrite).Assembly.Location, "--interrupt-write", store.ToString("N"),
                        operation.ToString("N"), before ? "before" : "after"
                    }
                }) ?? throw new InvalidOperationException("Child did not start.");
                await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(45));
                if (child.ExitCode != (before ? BeforeCommit : AfterCommit))
                    throw new InvalidOperationException($"Unexpected child exit {child.ExitCode}.");

                var row = db.Current();
                var receipt = db.Receipt(operation);
                if (before)
                {
                    if (row is not { Name: "Ana", Version: 1 } || receipt is not null)
                        throw new InvalidOperationException("Uncommitted write survived.");
                }
                else if (row is not { Name: "Committed", Version: 2 } ||
                         receipt is not { Name: "Committed", Version: 2 })
                    throw new InvalidOperationException("Committed row and receipt diverged.");

                var retry = db.Save(Edit(operation));
                if (retry.Applied != before || db.Current().Version != 2 || db.Receipt(operation)?.Version != 2)
                    throw new InvalidOperationException("Unexpected result after explicit retry.");
                Console.WriteLine($"Interrupted {(before ? "before" : "after")} commit: version={row.Version}, receipt={receipt is not null}.");
            }
            finally
            {
                File.Delete(TrialDatabase.Location(store));
            }
        }
    }
}
