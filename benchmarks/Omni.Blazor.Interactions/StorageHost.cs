using Omni.Blazor.Models;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal static class StorageHost
{
    internal static async Task RunAsync(Guid databaseId)
    {
        using var database = new TrialDatabase(databaseId);
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        var prefix = Guid.NewGuid().ToString("N");
        var api = app.MapGroup("/" + prefix);
        api.MapGet("/row", () => database.Current());
        api.MapGet("/receipt/{id:guid}", (Guid id) =>
            database.Receipt(id) is { } row ? Results.Ok(row) : Results.NotFound());
        api.MapPost("/row", (Mutation mutation, HttpContext context) =>
        {
            if (mutation.Id == Guid.Empty || mutation.Operation != DataGridFormOperation.Edit ||
                mutation.Key != 1 || mutation.Item is not { Id: 1 })
                return Results.BadRequest();

            var (applied, prior) = database.Save(mutation);
            if (applied)
            {
                context.Abort();
                return Results.Empty;
            }

            return prior is not null && prior.Name == mutation.Item.Name && prior.Version - 1 == mutation.Item.Version
                ? Results.Ok(prior) : Results.Conflict();
        });
        await app.StartAsync();
        Console.WriteLine($"{app.Urls.Single()}/{prefix}/");
        await Console.In.ReadLineAsync();
        await app.StopAsync();
    }
}
