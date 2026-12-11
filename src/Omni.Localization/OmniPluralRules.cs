using System.Globalization;

namespace Omni.Localization;

/// <summary>Cardinal plural selection compiled from Unicode CLDR 48, with locale inheritance.</summary>
public static partial class OmniPluralRules
{
    /// <summary>Returns a CLDR cardinal category. Decimal scale is significant (1 and 1.0 can differ).</summary>
    public static OmniPluralCategory GetCategory(CultureInfo culture, decimal count)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var operands = new PluralOperands(count);
        string name = culture.Name.ToLowerInvariant();
        while (name.Length > 0)
        {
            if (SelectCategory(name, operands) is { } category) return category;
            string? parent = GetCldrParent(name);
            if (parent is not null) name = parent;
            else
            {
                int separator = name.LastIndexOf('-');
                name = separator < 0 ? string.Empty : name[..separator];
            }
        }
        return OmniPluralCategory.Other;
    }
}
