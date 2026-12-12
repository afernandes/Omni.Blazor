namespace Omni.Blazor.Tests.Components.Data;

internal sealed class FixedInstantClock(DateTimeOffset instant) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => instant;
}
