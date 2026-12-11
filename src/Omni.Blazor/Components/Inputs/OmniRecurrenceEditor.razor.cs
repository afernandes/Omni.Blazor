using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniRecurrenceEditor
{
    /// <summary>Maximum occurrences in the preview, from 1 to 256. Default 10.</summary>
    [Parameter] public int PreviewCount { get; set; } = 10;

    /// <summary>Shows optional Unix and Quartz CRON import and export controls.</summary>
    [Parameter] public bool ShowCron { get; set; }

    private RecurrenceRule _rule = new(DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime), new(9, 0));
    private RecurrencePreview _preview = new([], false);
    private TimeZoneInfo _zone = TimeZoneInfo.Utc;
    private CronDialect _dialect;
    private string? _expression;
    private RecurrenceRule? _candidate;
    private RecurrencePreview? _candidatePreview;
    private string? _error;
    private string? _cronError;
    private string? _dayMessage;
    private DateOnly? _exception;
    private string? _exceptionError;
    private bool Locked => Disabled || ReadOnly;
    private string RootCss => CssBuilder.Default("omni-recurrence-editor").AddClass(Class).Build();
    private string Units => _rule.Frequency switch
    {
        RecurrenceFrequency.Daily => _rule.Interval == 1 ? Texts.RecurrenceUnitDay : Texts.RecurrenceDays,
        RecurrenceFrequency.Weekly => _rule.Interval == 1 ? Texts.RecurrenceUnitWeek : Texts.RecurrenceWeeks,
        _ => _rule.Interval == 1 ? Texts.RecurrenceUnitMonth : Texts.RecurrenceMonths
    };

    private bool SelectedDay(DayOfWeek day) => _rule.WeekDays is { Count: > 0 } days
        ? days.Contains(day) : day == _rule.Start.DayOfWeek;

    private string Summary(RecurrenceRule rule)
    {
        string days = string.Join(", ", Enum.GetValues<DayOfWeek>()
            .Where(day => rule.WeekDays is { Count: > 0 } selected ? selected.Contains(day) : day == rule.Start.DayOfWeek)
            .Select(FormattingCulture.DateTimeFormat.GetDayName));
        string pattern = (rule.Frequency, rule.Interval) switch
        {
            (RecurrenceFrequency.Daily, 1) => Texts.RecurrenceDailyOne,
            (RecurrenceFrequency.Weekly, 1) => string.Format(FormattingCulture, Texts.RecurrenceWeeklyOne, days),
            (RecurrenceFrequency.Monthly, 1) => string.Format(FormattingCulture, Texts.RecurrenceMonthlyOne, rule.Start.Day),
            (RecurrenceFrequency.Weekly, _) => string.Format(FormattingCulture, Texts.RecurrenceSummaryWeekly, rule.Interval, days),
            (RecurrenceFrequency.Monthly, _) => string.Format(FormattingCulture, Texts.RecurrenceSummaryMonthly, rule.Interval, rule.Start.Day),
            _ => string.Format(FormattingCulture, Texts.RecurrenceSummaryDaily, rule.Interval)
        };
        var parts = new List<string> { string.Format(FormattingCulture, Texts.RecurrenceAtTime,
            pattern, rule.Time.ToString("t", FormattingCulture), rule.TimeZoneId) };
        if (rule.Count is { } count) parts.Add($"{Texts.RecurrenceCount}: {count}");
        if (rule.Until is { } until) parts.Add($"{Texts.RecurrenceUntil}: {until.ToString("d", FormattingCulture)}");
        return string.Join(" · ", parts);
    }

    private string LocalTime(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, _zone).ToString("g", FormattingCulture);

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RegisterParameter<(RecurrenceRule?, int)>(nameof(Value))
            .WithParameter(() => (Value, PreviewCount))
            .WithChangeHandler(() =>
            {
                _rule = Value ?? _rule;
                Recompute();
                StateHasChanged();
            }).Attach();
        Recompute();
    }

    private void Recompute()
    {
        ClearCandidate();
        _error = Validate(_rule);
        _preview = _error is null ? RecurrenceCalculator.Preview(_rule, PreviewCount) : new([], false);
    }

    private string? Validate(RecurrenceRule rule)
    {
        if (string.IsNullOrWhiteSpace(rule.TimeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(rule.TimeZoneId, out var zone))
            return Texts.RecurrenceBadZone;
        _zone = zone;
        if (rule.Interval is < 1 or > 3650) return Texts.RecurrenceBadInterval;
        if (rule.Count is <= 0) return Texts.RecurrenceBadCount;
        if (rule.Until < rule.Start) return Texts.RecurrenceBadUntil;
        if (rule.ExcludedDates?.Count > 256) return Texts.RecurrenceExceptionLimit;
        if (PreviewCount is < 1 or > 256 || !Enum.IsDefined(rule.Frequency)
            || rule.WeekDays?.Any(day => !Enum.IsDefined(day)) == true) return Texts.DataGridFormValidationFailed;
        return null;
    }

    private async Task ApplyAsync(RecurrenceRule rule)
    {
        if (Locked) return;
        _rule = rule;
        _dayMessage = null;
        _exceptionError = null;
        Recompute();
        if (_error is null) await SetValueAsync(rule);
    }

    private static readonly RecurrenceFrequency[] Frequencies = Enum.GetValues<RecurrenceFrequency>();
    private static readonly CronDialect[] Dialects = Enum.GetValues<CronDialect>();

    private static readonly string[] TimeZoneIds = TimeZoneInfo.GetSystemTimeZones()
        .Select(zone => TimeZoneInfo.TryConvertWindowsIdToIanaId(zone.Id, out var iana) ? iana : zone.Id)
        .Append("UTC")
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Order(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    private Task ChangeZoneAsync(string? value)
    {
        string zone = value?.Trim() ?? string.Empty;
        return zone == _rule.TimeZoneId ? Task.CompletedTask : ApplyAsync(_rule with { TimeZoneId = zone });
    }

    private string FrequencyText(RecurrenceFrequency frequency) => frequency switch
    {
        RecurrenceFrequency.Daily => Texts.RecurrenceDaily,
        RecurrenceFrequency.Weekly => Texts.RecurrenceWeekly,
        RecurrenceFrequency.Monthly => Texts.RecurrenceMonthly,
        _ => frequency.ToString()
    };

    private Task ChangeDayAsync(DayOfWeek day, bool selected)
    {
        var days = Enum.GetValues<DayOfWeek>().Where(SelectedDay).ToHashSet();
        if (selected) days.Add(day);
        else days.Remove(day);
        if (days.Count > 0) return ApplyAsync(_rule with { WeekDays = days });
        _dayMessage = Texts.RecurrenceLastDay;
        return Task.CompletedTask;
    }

    private Task AddExceptionAsync()
    {
        if (_exception is not { } date) return Task.CompletedTask;
        var dates = _rule.ExcludedDates?.ToHashSet() ?? [];
        dates.Add(date);
        if (dates.Count > 256)
        {
            _exceptionError = Texts.RecurrenceExceptionLimit;
            return Task.CompletedTask;
        }
        _exception = null;
        return ApplyAsync(_rule with { ExcludedDates = dates });
    }

    private void ClearCandidate()
    {
        _candidate = null;
        _candidatePreview = null;
        _cronError = null;
    }

    private void InspectCron()
    {
        ClearCandidate();
        if (Locked || _error is not null) return;
        var candidate = RecurrenceCron.Import(_expression, _dialect, _rule);
        _cronError = candidate is null ? Texts.RecurrenceUnsupported : Validate(candidate);
        if (_cronError is not null || candidate is null) return;
        _candidate = candidate;
        _candidatePreview = RecurrenceCalculator.Preview(candidate, PreviewCount);
    }
}
