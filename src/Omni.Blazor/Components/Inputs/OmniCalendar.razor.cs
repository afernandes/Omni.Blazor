using Microsoft.AspNetCore.Components;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniCalendar : IAsyncDisposable
{
    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private ElementRegistration? _keys;

    private bool IsChosen(DateOnly day) =>
        day == Selected || day == RangeStart ||
        (RangeStart is { } start && RangeEnd is { } end &&
         ((day >= start && day <= end) || (day >= end && day <= start)));

    private async Task SyncKeysAsync()
    {
        if (_showYears)
        {
            await ReleaseKeysAsync();
        }
        else if (_keys is null)
        {
            _keys = new ElementRegistration();
            await _keys.AttachAsync(Inputs, "mountCalendarKeys", _gridRef);
        }
    }

    private ValueTask ReleaseKeysAsync()
    {
        var keys = _keys;
        _keys = null;
        return keys?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync() => ReleaseKeysAsync();
}
