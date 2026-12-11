namespace Omni.Blazor.Models;

/// <summary>Bounded UTC occurrences and whether the scan horizon prevented finding the requested preview.</summary>
public sealed record RecurrencePreview(IReadOnlyList<DateTimeOffset> Occurrences, bool HorizonReached);
