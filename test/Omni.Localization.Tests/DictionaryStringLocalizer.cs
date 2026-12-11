using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Omni.Localization.Tests;

internal sealed class DictionaryStringLocalizer : IStringLocalizer<StringLocalizerAdapterTests>
{
    public Dictionary<string, string> Values { get; } = new();
    public CultureInfo? ObservedCulture { get; private set; }
    public bool Fail { get; set; }
    public LocalizedString this[string name]
    {
        get
        {
            ObservedCulture = CultureInfo.CurrentUICulture;
            if (Fail) throw new IOException("provider failed");
            return Values.TryGetValue(name, out var value) ? new(name, value) : new(name, name, true);
        }
    }
    public LocalizedString this[string name, params object[] arguments] => new(name, string.Format(CultureInfo.CurrentCulture, this[name].Value, arguments));
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => Values.Select(x => new LocalizedString(x.Key, x.Value));
}
