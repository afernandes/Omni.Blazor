using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniCommandPalette
{
    [Inject] private ILogger<OmniCommandPalette> Logger { get; set; } = default!;

    private void OnInput(ChangeEventArgs e)
    {
        ResetSearchState();
        _query = e.Value?.ToString() ?? "";
        Recompute();

        if (CommandSource is { } source && AtRoot && !string.IsNullOrWhiteSpace(_query))
        {
            ObserveTask(TriggerSearchAsync(source, _query), "OmniCommandPalette.Search");
        }
    }

    private void CancelSearch()
    {
        var pending = _debounceCts;
        _debounceCts = null;
        pending?.Cancel();
        pending?.Dispose();
    }

    private async Task TriggerSearchAsync(Func<string, Task<IEnumerable<OmniCommand>>> source, string query)
    {
        var current = new CancellationTokenSource();
        _debounceCts = current;
        var token = current.Token;

        try
        {
            await Task.Delay(SearchDebounce, token);
            token.ThrowIfCancellationRequested();
            _loading = true;
            StateHasChanged();

            List<OmniCommand> commands;
            try
            {
                var results = await source(query);
                if (token.IsCancellationRequested)
                {
                    return;
                }

                commands = results?.Where(command => command is not null).ToList() ?? [];
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (!token.IsCancellationRequested)
                {
                    Logger.LogWarning(exception, "Command search failed. Keeping local matches.");
                }

                return;
            }

            if (ReferenceEquals(_debounceCts, current))
            {
                _dynamic = commands;
                _dynamicSet = new(commands);
            }
        }
        catch (OperationCanceledException)
        {
            // Both the debounce and the provider may be cancelled.
        }
        finally
        {
            if (ReferenceEquals(_debounceCts, current))
            {
                _debounceCts = null;
                current.Dispose();
                _loading = false;
                Recompute();
                StateHasChanged();
            }
        }
    }
}
