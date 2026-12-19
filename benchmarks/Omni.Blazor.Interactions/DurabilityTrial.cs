using System.Diagnostics;
using Omni.Blazor.Models;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class DurabilityTrial
{
    internal static async Task RunAsync()
    {
        await RestartAsync(false);
        await RestartAsync(true);
        await InterruptedWrite.VerifyAsync();
        await ConcurrentWrites.RunAsync();
        IsolationTrial.Run();
    }

    private static async Task RestartAsync(bool recovery)
    {
        var id = Guid.NewGuid();
        var operation = new Mutation(Guid.NewGuid(), DataGridFormOperation.Edit, 1,
            new RecoveryRow { Id = 1, Name = "Ana Maria", Version = 1 });
        try
        {
            await WithHostAsync(id, async client =>
            {
                if (recovery)
                {
                    using var checkpoint = await client.PostAsJsonAsync("checkpoint", operation);
                    checkpoint.EnsureSuccessStatusCode();
                    using var early = await client.DeleteAsync($"pending/{operation.Id}");
                    if (early.StatusCode != System.Net.HttpStatusCode.Conflict)
                        throw new InvalidOperationException("Removed a pending operation without a receipt.");
                }
                try
                {
                    using var response = await client.PostAsJsonAsync("row", operation);
                    throw new InvalidOperationException("Expected a dropped response.");
                }
                catch (HttpRequestException)
                {
                    // Only the next server can establish whether the transaction committed.
                }
            });

            await WithHostAsync(id, async client =>
            {
                var restored = await client.GetFromJsonAsync<Guid?>("pending");
                if (restored != (recovery ? operation.Id : (Guid?)null))
                    throw new InvalidOperationException("Unexpected checkpoint after restart.");
                var receipt = await client.GetFromJsonAsync<RecoveryRow>($"receipt/{restored ?? operation.Id}");
                if (recovery)
                {
                    if (receipt is not { Version: 2, Name: "Ana Maria" })
                        throw new InvalidOperationException("Missing receipt after restart.");
                    using var wrong = await client.DeleteAsync($"pending/{Guid.NewGuid()}");
                    if (wrong.StatusCode != System.Net.HttpStatusCode.Conflict)
                        throw new InvalidOperationException("Removed an unrelated checkpoint.");
                    using var clear = await client.DeleteAsync($"pending/{restored}");
                    clear.EnsureSuccessStatusCode();
                    return;
                }
                using var replay = await client.PostAsJsonAsync("row", operation);
                var result = await replay.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RecoveryRow>();
                var current = await client.GetFromJsonAsync<RecoveryRow>("row");
                foreach (var row in new[] { receipt, result, current })
                {
                    if (row is not { Id: 1, Version: 2, Name: "Ana Maria" })
                        throw new InvalidOperationException("Receipt or row changed across restart.");
                }
            });
            await WithHostAsync(id, async client =>
            {
                if (await client.GetFromJsonAsync<Guid?>("pending") is not null ||
                    await client.GetFromJsonAsync<RecoveryRow>("row") is not { Version: 2, Name: "Ana Maria" })
                    throw new InvalidOperationException("Checkpoint or row changed on the second restart.");
            });
            Console.WriteLine($"Restart: recovery={recovery}, three processes, one increment, receipt recovered.");
        }
        finally
        {
            File.Delete(TrialDatabase.Location(id));
        }
    }

    private static async Task WithHostAsync(Guid id, Func<HttpClient, Task> test)
    {
        using var host = Process.Start(new ProcessStartInfo("dotnet")
        {
            ArgumentList = { typeof(StorageHost).Assembly.Location, "--storage-host", id.ToString("N") },
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        }) ?? throw new InvalidOperationException("Storage host did not start.");
        try
        {
            var address = await host.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(45));
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || !uri.IsLoopback)
                throw new InvalidOperationException("Missing loopback address.");
            using var client = new HttpClient { BaseAddress = uri, Timeout = TimeSpan.FromSeconds(20) };
            await test(client);
        }
        finally
        {
            host.StandardInput.Close();
            await host.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(45));
            if (host.ExitCode != 0)
                throw new InvalidOperationException($"Server exited with {host.ExitCode}.");
        }
    }
}
