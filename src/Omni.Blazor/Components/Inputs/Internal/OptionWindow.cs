using Microsoft.AspNetCore.Components.Web.Virtualization;

namespace Omni.Blazor.Components;

internal static class OptionWindow
{
    internal const int Threshold = 200;
    internal const int RowHeight = 36;

    internal static ValueTask<ItemsProviderResult<int>> LoadAsync(ItemsProviderRequest request, int total)
    {
        var count = Math.Clamp(total - request.StartIndex, 0, request.Count);
        return ValueTask.FromResult(new ItemsProviderResult<int>(
            Enumerable.Range(request.StartIndex, count), total));
    }
}
