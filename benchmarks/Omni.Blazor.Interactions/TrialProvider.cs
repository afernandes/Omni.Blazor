using System.Net;
using Omni.Blazor.Models;

namespace Omni.Blazor.Interactions;

// Edit-only test provider. The API endpoint is bound to this benchmark, never to a browser-supplied host.
internal sealed class TrialProvider(HttpTrial trial) : IDataGridFormTrackedProvider<RecoveryRow, int>
{
    public async ValueTask<GridLoadResult<RecoveryRow>> LoadAsync(GridState<RecoveryRow> state, CancellationToken token)
    {
        var row = await trial.Client.GetFromJsonAsync<RecoveryRow>("row", token)
            ?? throw new InvalidDataException("Missing row.");
        return new([row], 1);
    }

    public async ValueTask<DataGridFormMutationResult<RecoveryRow>> PersistAsync(
        DataGridFormMutation<RecoveryRow, int> mutation, CancellationToken token)
    {
        using var response = await trial.Client.PostAsJsonAsync("row", mutation, token);
        if (response.StatusCode == HttpStatusCode.Conflict)
            return DataGridFormMutationResult<RecoveryRow>.Conflict();

        response.EnsureSuccessStatusCode();
        var row = await response.Content.ReadFromJsonAsync<RecoveryRow>(token);
        return row is null ? DataGridFormMutationResult<RecoveryRow>.OutcomeUnknown()
            : DataGridFormMutationResult<RecoveryRow>.Success(row);
    }

    public Task<RecoveryRow?> ReceiptAsync(Guid id, CancellationToken token)
        => trial.Client.GetFromJsonAsync<RecoveryRow>($"receipts/{id}", token);

    public Task<bool> ValidateAsync(string name, CancellationToken token)
        => trial.Client.GetFromJsonAsync<bool>($"validate/{Uri.EscapeDataString(name)}", token);

    public ValueTask<DataGridFormMutationResult<RecoveryRow>> CreateAsync(RecoveryRow item, CancellationToken token)
        => ValueTask.FromResult(DataGridFormMutationResult<RecoveryRow>.Forbidden());

    public ValueTask<DataGridFormMutationResult<RecoveryRow>> UpdateAsync(int key, RecoveryRow item, CancellationToken token)
        => throw new InvalidOperationException("Expected the tracked write path.");

    public ValueTask<DataGridFormMutationResult<RecoveryRow>> DeleteAsync(int key, CancellationToken token)
        => ValueTask.FromResult(DataGridFormMutationResult<RecoveryRow>.Forbidden());
}
