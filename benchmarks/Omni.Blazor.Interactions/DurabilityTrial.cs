using System.Diagnostics;
using Omni.Blazor.Models;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class DurabilityTrial
{
    internal static async Task RunAsync()
    {
        var id = Guid.NewGuid();
        var operation = new Mutation(Guid.NewGuid(), DataGridFormOperation.Edit, 1,
            new RecoveryRow { Id = 1, Name = "Ana Maria", Version = 1 });
        try
        {
            await WithHostAsync(id, async client =>
            {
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
                var receipt = await client.GetFromJsonAsync<RecoveryRow>($"receipt/{operation.Id}");
                using var replay = await client.PostAsJsonAsync("row", operation);
                var result = await replay.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RecoveryRow>();
                var current = await client.GetFromJsonAsync<RecoveryRow>("row");
                foreach (var row in new[] { receipt, result, current })
                {
                    if (row is not { Id: 1, Version: 2, Name: "Ana Maria" })
                        throw new InvalidOperationException("Receipt or row changed across restart.");
                }
            });
            await InterruptedWrite.VerifyAsync();
            await ConcurrentWrites.RunAsync();
            IsolationTrial.Run();
            Console.WriteLine("Restart: two server processes, one version increment, receipt recovered.");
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
