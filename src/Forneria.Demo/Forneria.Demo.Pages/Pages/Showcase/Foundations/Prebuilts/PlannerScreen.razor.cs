namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Prebuilts;

public partial class PlannerScreen
{
    private DateOnly _date = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
    private string _draft = "";
    private readonly List<(int Id, DateOnly Date, string Label)> _items = [];
    private readonly HashSet<int> _completed = [];
    private IEnumerable<(int Id, DateOnly Date, string Label)> Today => _items.Where(item => item.Date == _date);

    private IEnumerable<DateOnly> Week => Enumerable.Range(0, 7)
        .Select(offset => _date.DayNumber - ((int)_date.DayOfWeek + 6) % 7 + offset)
        .Where(day => day >= 0 && day <= DateOnly.MaxValue.DayNumber)
        .Select(DateOnly.FromDayNumber);

    private void Add()
    {
        if (string.IsNullOrWhiteSpace(_draft)) return;
        _items.Add((_items.Count, _date, _draft.Trim()));
        _draft = "";
    }

    private void Toggle(int id)
    {
        if (!_completed.Add(id)) _completed.Remove(id);
    }

    private void Postpone(int id)
    {
        var item = _items[id];
        if (item.Date == DateOnly.MaxValue) return;
        _items[id] = (id, item.Date.AddDays(1), item.Label);
        _completed.Remove(id);
    }
}
