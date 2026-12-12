namespace Forneria.Demo.Pages.Pages.Showcase;

internal sealed class AuditClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 1, 2, 1, 0, 0, TimeSpan.Zero);
}
