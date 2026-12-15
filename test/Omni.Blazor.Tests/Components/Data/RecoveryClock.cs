namespace Omni.Blazor.Tests.Components.Data;

internal sealed class RecoveryClock : TimeProvider
{
    private DateTimeOffset _now = DateTimeOffset.UtcNow;

    public override DateTimeOffset GetUtcNow() => _now;

    internal void Advance() => _now += TimeSpan.FromMinutes(1);
}
