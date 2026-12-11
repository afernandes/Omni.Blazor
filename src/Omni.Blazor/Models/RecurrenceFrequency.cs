namespace Omni.Blazor.Models;

/// <summary>Civil-calendar frequency for recurring appointments.</summary>
public enum RecurrenceFrequency
{
    /// <summary>Repeat every configured number of days.</summary>
    Daily,
    /// <summary>Repeat on selected weekdays in eligible weeks.</summary>
    Weekly,
    /// <summary>Repeat on the start day of eligible months; nonexistent dates are skipped.</summary>
    Monthly
}
