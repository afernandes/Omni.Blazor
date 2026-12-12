using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniChat
{
    /// <summary>Presentation time zone. Null preserves host-local defaults and existing civil dates.</summary>
    [Parameter] public TimeZoneInfo? DisplayTimeZone { get; set; }

    /// <summary>Clock for the current instant. Defaults to the system clock.</summary>
    [Parameter] public TimeProvider Clock { get; set; } = TimeProvider.System;

    private DateTime DisplayTimestamp(DateTime value)
        => DisplayTimeZone is null || value.Kind == DateTimeKind.Unspecified
            ? value
            : TimeZoneInfo.ConvertTimeFromUtc(value.ToUniversalTime(), DisplayTimeZone);

    private DateTime NewTimestamp()
    {
        var instant = Clock.GetUtcNow();
        return DisplayTimeZone is null ? instant.LocalDateTime : instant.UtcDateTime;
    }
}
