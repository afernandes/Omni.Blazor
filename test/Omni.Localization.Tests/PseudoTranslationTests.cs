using System.Globalization;

namespace Omni.Localization.Tests;

public sealed class PseudoTranslationTests
{
    [Theory]
    [InlineData("en-XA", "［", "］")]
    [InlineData("ar-XB", "\u200f⟦", "⟧\u200f")]
    public void TryGetTranslation_Pseudocultura_PreservaFormatosEExpandeAlfabeto(string culture, string start, string end)
    {
        const string original = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz {{literal}} {0:N2}";
        var resource = new OmniLocalizationResource<PseudoTranslationTests>("en", "en", new Dictionary<string, string> { ["Letters.Other"] = original });
        var provider = new OmniPseudoTranslationProvider<PseudoTranslationTests>(resource);
        Assert.True(provider.TryGetTranslation(new("Letters", CultureInfo.GetCultureInfo(culture), 2, OmniPluralCategory.Two), out var text));
        Assert.StartsWith(start, text);
        Assert.EndsWith(end, text);
        Assert.Contains("{0:N2}", text);
        Assert.Contains("{{", text);
        Assert.True(text.Length > original.Length);
        Assert.Contains("Åå", text);
        Assert.DoesNotContain("ABC", text);
        Assert.False(provider.TryGetTranslation(new("Missing", CultureInfo.GetCultureInfo(culture), null, null), out _));
        Assert.False(provider.TryGetTranslation(new("Letters", CultureInfo.GetCultureInfo("en"), 2, OmniPluralCategory.Other), out _));
    }
}
