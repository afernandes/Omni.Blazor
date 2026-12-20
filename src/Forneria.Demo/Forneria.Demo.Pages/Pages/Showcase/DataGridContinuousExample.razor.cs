using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class DataGridContinuousExample
{
    private static async ValueTask<GridLoadResult<int>> LoadAsync(GridState<int> state, CancellationToken token)
    {
        const int total = 1_000_000;
        await Task.Delay(80, token);
        bool descending = state.Sort.FirstOrDefault()?.Direction == SortDirection.Descending;
        int count = Math.Clamp(total - state.Skip, 0, state.Top);
        var items = Enumerable.Range(state.Skip, count)
            .Select(index => descending ? total - index : index + 1)
            .ToArray();
        return new GridLoadResult<int>(items, total);
    }
}
