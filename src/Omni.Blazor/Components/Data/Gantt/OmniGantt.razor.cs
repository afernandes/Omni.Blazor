using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniGantt<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem>
{
    /// <summary>Presentation time zone. Null preserves host-local defaults and existing civil dates.</summary>
    [Parameter] public TimeZoneInfo? DisplayTimeZone { get; set; }

    /// <summary>Clock for the current instant. Defaults to the system clock.</summary>
    [Parameter] public TimeProvider Clock { get; set; } = TimeProvider.System;

    private DateTime _displayNow;

    private DateTime GetDisplayTime()
        => TimeZoneInfo.ConvertTime(Clock.GetUtcNow(), DisplayTimeZone ?? TimeZoneInfo.Local).DateTime;
}
