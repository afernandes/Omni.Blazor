using System.Net;
using Microsoft.Playwright;
using Omni.Blazor.Models;
using static Microsoft.Playwright.Assertions;
using Mutation = Omni.Blazor.Models.DataGridFormMutation<Omni.Blazor.Interactions.RecoveryRow, int>;

namespace Omni.Blazor.Interactions;

internal sealed class HttpTrial : IDisposable
{
    private readonly string _prefix = Guid.NewGuid().ToString("N");
    private readonly Lock _gate = new();
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TrialDatabase _database = new();
    private Mutation? _first;
    private int _requests;
    private int _receipts;
    private int _staleWrites;
    private int _validations;
    private int _offlineAttempts;
    private readonly TaskCompletionSource _retryStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _retryComplete = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _slow = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal HttpClient Client { get; } = new() { Timeout = TimeSpan.FromSeconds(15) };

    internal void Map(WebApplication app)
    {
        var api = app.MapGroup("/" + _prefix);
        api.MapGet("/row", () =>
        {
            lock (_gate) return Results.Ok(_database.Current());
        });
        api.MapGet("/receipts/{id:guid}", (Guid id) =>
        {
            lock (_gate)
            {
                _receipts++;
                return _database.Receipt(id) is { } row ? Results.Ok(row) : Results.NotFound();
            }
        });
        api.MapPost("/row", Write);
        api.MapGet("/validate/{name}", ValidateAsync);
    }

    private IResult Write(HttpContext context, Mutation mutation)
    {
        lock (_gate)
        {
            _requests++;
            if (mutation.Operation != DataGridFormOperation.Edit || mutation.Id == Guid.Empty ||
                mutation.Key != 1 || mutation.Item.Id != 1)
                return Results.BadRequest();

            var (applied, prior) = _database.Save(mutation);
            if (prior is not null)
                return prior.Name == mutation.Item.Name && prior.Version - 1 == mutation.Item.Version
                    ? Results.Ok(prior) : Results.Conflict();

            if (!applied)
            {
                _staleWrites++;
                return Results.Conflict();
            }

            if (_first is not null)
                throw new InvalidOperationException("Unexpected second commit.");
            _first = mutation;
        }

        // Drop the connection only after the version and receipt have been committed together.
        context.Abort();
        return Results.Empty;
    }

    private async Task<IResult> ValidateAsync(string name, CancellationToken token)
    {
        Interlocked.Increment(ref _validations);
        if (name == "offline")
        {
            if (Interlocked.Increment(ref _offlineAttempts) == 1)
                return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            _retryStarted.TrySetResult();
            await _retryComplete.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
            return Results.Ok(true);
        }
        if (name == "slow")
        {
            _slow.TrySetResult();
            await _release.Task.WaitAsync(TimeSpan.FromSeconds(12), token);
            return Results.Ok(false);
        }
        if (name == "pending")
        {
            _started.TrySetResult();
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(20), token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                _cancelled.TrySetResult();
                throw;
            }
        }
        return Results.Ok(name != "bad");
    }

    // Single synthetic user in the expiration trial only.
    internal DataGridFormRecovery<RecoveryRow, int>? Recovery { get; private set; }

    internal async Task RunAsync(IBrowser browser, string url, CircuitCounters counters, bool expired)
    {
        if (expired) Recovery = new(row => row.Copy(), TimeSpan.FromMinutes(2));
        Client.BaseAddress = new Uri($"{url}/{_prefix}/");
        await using var context = await browser.NewContextAsync(new() { Locale = "pt-BR" });
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
        context.Page += (_, page) => page.PageError += (_, error) => errors.Enqueue(error);
        var first = await context.NewPageAsync();
        await first.AddInitScriptAsync("""
            window.WebSocket = class extends WebSocket {
                constructor(...args) {
                    super(...args);
                    if (new URL(this.url).pathname === '/_blazor') window.circuitSocket = this;
                }
            };
            """);
        var second = await context.NewPageAsync();
        if (expired) await EditAsync(first, url, "Ana Maria");
        else await Task.WhenAll(EditAsync(first, url, "Ana Maria"), EditAsync(second, url, "Ana B"));
        await first.Locator(".omni-data-grid-form-editor .omni-btn-primary").ClickAsync();
        var pending = first.Locator(".omni-data-grid-form-pending code");
        await Expect(pending).ToBeVisibleAsync();
        var id = Guid.Parse(await pending.InnerTextAsync());
        Mutation original;
        lock (_gate)
        {
            original = _first ?? throw new InvalidOperationException("Missing commit.");
            if (id != original.Id || _requests != 1)
                throw new InvalidOperationException("Unexpected write or receipt ID.");
        }
        if (expired)
        {
            await context.SetOfflineAsync(true);
            await first.EvaluateAsync("() => window.circuitSocket.close(4001, 'Expire')");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            while (counters.Closed < 1 || Recovery!.PendingId != id)
                await Task.Delay(100, timeout.Token);
            await context.SetOfflineAsync(false);
            await first.ReloadAsync();
            await first.Locator("tbody button").Filter(new() { HasText = "Editar" }).ClickAsync();
        }
        else
        {
            await first.EvaluateAsync("() => window.circuitSocket.close(4001, 'Pending receipt')");
            await first.WaitForFunctionAsync("() => window.circuitSocket.readyState === WebSocket.OPEN");
        }
        await Expect(pending).ToHaveTextAsync(id.ToString());
        var alert = first.GetByRole(AriaRole.Alert).Filter(new() { HasText = id.ToString() });
        var reconcile = alert.GetByRole(AriaRole.Button, new() { Name = "Consultar recibo" });
        await Expect(reconcile).ToBeVisibleAsync();
        await reconcile.FocusAsync();
        await first.Keyboard.PressAsync("Enter");
        await Expect(pending).ToHaveCountAsync(0);
        await Expect(first.Locator("tbody")).ToContainTextAsync("Ana Maria");
        lock (_gate)
        {
            if (_receipts != 1 || _requests != 1)
                throw new InvalidOperationException("Reconciliation must only read the receipt.");
        }

        if (expired)
        {
            if (counters.Opened != 2 || counters.Closed != 1 || !errors.IsEmpty ||
                Recovery!.PendingId is not null || _database.Current().Version != 2)
                throw new InvalidOperationException($"Unexpected recovery state: {string.Join(", ", errors)}");
            Console.WriteLine("Expired: circuits=2 closed=1 posts=1 receipts=1 version=2");
            return;
        }

        await second.Locator(".omni-data-grid-form-editor .omni-btn-primary").ClickAsync();
        await Expect(second.GetByRole(AriaRole.Alert).Filter(new() { HasText = "alterado" })).ToBeVisibleAsync();
        await Expect(second.Locator(".omni-data-grid-form-editor input[name=Name]")).ToHaveValueAsync("Ana B");

        using var replay = await Client.PostAsJsonAsync("row", original);
        var receipt = await replay.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<RecoveryRow>();
        var changed = original.Item.Copy();
        changed.Name = "Changed";
        using var mismatch = await Client.PostAsJsonAsync("row", original with { Item = changed });
        lock (_gate)
        {
            if (receipt is not { Version: 2, Name: "Ana Maria" } || mismatch.StatusCode != HttpStatusCode.Conflict ||
                _staleWrites != 1 || _requests != 4 || _database.Current() is not { Version: 2, Name: "Ana Maria" })
                throw new InvalidOperationException("Unexpected replay result.");
        }

        await CheckValidationAsync(first);
        if (!errors.IsEmpty)
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        if (counters.Opened != 2 || counters.Connected != 3 || Volatile.Read(ref _validations) != 6 || Volatile.Read(ref _offlineAttempts) != 2)
            throw new InvalidOperationException($"Expected 2 circuits, 3 connections and 6 validations. Observed {counters.Opened}, {counters.Connected}, {_validations}.");
        Console.WriteLine("HTTP: 2 circuits, 1 reconnect, 4 POSTs, 1 commit, 1 receipt lookup, 2 conflicts, 6 validations (1 cancelled).");
    }

    private static async Task EditAsync(IPage page, string url, string name)
    {
        await page.GotoAsync(url);
        await page.Locator("tbody button").Filter(new() { HasText = "Editar" }).ClickAsync();
        var input = page.Locator(".omni-data-grid-form-editor input[name=Name]");
        await Expect(input).ToHaveValueAsync("Ana");
        await input.FocusAsync();
        await input.FillAsync(name);
        await Expect(input).ToHaveValueAsync(name);
    }

    private async Task CheckValidationAsync(IPage page)
    {
        var section = page.Locator("#validation");
        var input = section.Locator("input[name=Name]");
        var submit = section.Locator("button[type=submit]");
        var toggle = section.GetByText("Alternar formulário", new() { Exact = true });
        var accepted = section.Locator("#accepted");
        async Task FillAsync(string value)
        {
            await input.FocusAsync();
            await input.FillAsync(value);
            await input.BlurAsync();
            await Expect(section.Locator("#edited")).ToHaveTextAsync(value);
        }

        await FillAsync("bad");
        await submit.ClickAsync();
        var summary = section.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Corrija" });
        await Expect(summary).ToContainTextAsync("Nome indisponível");
        await Expect(section.GetByRole(AriaRole.Textbox, new() { Name = "Name" })).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(accepted).ToHaveTextAsync("0");
        await FillAsync("offline");
        await submit.ClickAsync();
        await Expect(summary).ToContainTextAsync("Serviço indisponível");
        await Expect(accepted).ToHaveTextAsync("0");

        // Retry the same input twice while the endpoint is still busy.
        await Expect(input).ToHaveValueAsync("offline");
        await submit.EvaluateAsync("button => { button.form.requestSubmit(); button.form.requestSubmit(); }");
        await _retryStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Expect(accepted).ToHaveTextAsync("0");
        _retryComplete.TrySetResult();
        await Expect(summary).ToHaveCountAsync(0);
        await Expect(accepted).ToHaveTextAsync("1");

        await FillAsync("pending");
        await submit.ClickAsync();
        await _started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await toggle.ClickAsync();
        await _cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Expect(input).ToHaveCountAsync(0);
        await Expect(accepted).ToHaveTextAsync("1");
        await toggle.ClickAsync();
        var check = section.GetByText("Validar agora", new() { Exact = true });
        await FillAsync("slow");
        await check.ClickAsync();
        await _slow.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await FillAsync("current");
        await submit.ClickAsync();
        await Expect(accepted).ToHaveTextAsync("2");
        _release.TrySetResult();
        await Expect(section.Locator("#completed")).ToHaveTextAsync("slow=False");
        await Expect(summary).ToHaveCountAsync(0);
        await Expect(input).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(section).Not.ToContainTextAsync("Nome indisponível");
        await Expect(section).Not.ToContainTextAsync("Serviço indisponível");
        await Expect(accepted).ToHaveTextAsync("2");
    }

    public void Dispose()
    {
        Client.Dispose();
        _database.Dispose();
    }
}
