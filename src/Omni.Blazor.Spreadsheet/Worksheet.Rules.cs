namespace Omni.Blazor.Spreadsheet;

public sealed partial class Worksheet
{
    private readonly HashSet<SheetRegion> _protectedRegions = [];

    private void CheckRegion(SheetRegion region)
    {
        if (!Contains(region.Start) || !Contains(region.End) || !region.Contains(region.Start))
            throw new ArgumentOutOfRangeException(nameof(region));
    }

    public void ProtectRow(int row, bool locked = true) =>
        ProtectRange(new(new(row, 0), new(row, Columns - 1)), locked);

    public void ProtectColumn(int column, bool locked = true) =>
        ProtectRange(new(new(0, column), new(Rows - 1, column)), locked);

    /// <summary>Remove only the exact restriction supplied. Other overlapping locks remain in effect.</summary>
    public void ProtectRange(SheetRegion region, bool locked = true)
    {
        CheckRegion(region);
        if (locked ? _protectedRegions.Add(region) : _protectedRegions.Remove(region))
            _history.ForgetHistory();
    }

    private bool IsLocked(CellAddress address) =>
        _locked.Contains(address) || _protectedRegions.Any(region => region.Contains(address));

    public bool CanEdit(CellAddress address) => Contains(address) && Span(address) != 0 && !IsLocked(address);

    private readonly Dictionary<SheetRegion, CellValidation> _validations = [];
    private readonly Dictionary<SheetRegion, Func<CellAddress, object, string?>> _styles = [];

    /// <summary>Replace the rule for this exact rectangle or remove it with null. Overlapping rules all apply.</summary>
    public void SetValidation(SheetRegion region, CellValidation? rule)
    {
        CheckRegion(region);
        if (rule is null) _validations.Remove(region);
        else _validations[region] = rule;
        _history.ForgetHistory();
    }

    private string? ValidateRules(CellAddress address, string text)
    {
        foreach (var (region, rule) in _validations)
            if (region.Contains(address) && rule.Validate(text) is { } message) return message;
        return Validator?.Invoke(address, text);
    }

    /// <summary>Apply a CSS class based on the calculated cell value. Pass null to remove this region's rule.</summary>
    public void SetConditionalClass(SheetRegion region, Func<CellAddress, object, string?>? rule)
    {
        CheckRegion(region);
        if (rule is null) _styles.Remove(region);
        else _styles[region] = rule;
    }

    public string? GetCellClass(CellAddress address)
    {
        if (_styles.Count == 0 && ConditionalClass is null) return null;
        var value = Value(address);
        var css = Omni.Blazor.Utilities.CssBuilder.Default(ConditionalClass?.Invoke(address, value) ?? "");
        foreach (var (region, rule) in _styles)
            if (region.Contains(address)) css = css.AddClass(rule(address, value));
        return css.Build();
    }
}
