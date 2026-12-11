using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace Omni.Localization.Tests;

public sealed class StringLocalizerAdapterTests
{
    [Theory]
    [InlineData("Count.One", "singular")]
    [InlineData("Count.Other", "fallback")]
    [InlineData("Count", "base")]
    public void TryGetTranslation_Plural_RestauraCulturaDepoisDaResolucao(string key, string value)
    {
        var source = new DictionaryStringLocalizer();
        source.Values[key] = value;
        var adapter = new StringLocalizerOmniTranslationProvider<StringLocalizerAdapterTests, StringLocalizerAdapterTests>(source);
        var before = CultureInfo.CurrentUICulture;
        Assert.True(adapter.TryGetTranslation(new("Count", CultureInfo.GetCultureInfo("fr"), 1, OmniPluralCategory.One), out var text));
        Assert.Equal(value, text);
        Assert.Equal("fr", source.ObservedCulture?.Name);
        Assert.Same(before, CultureInfo.CurrentUICulture);
        Assert.False(adapter.TryGetTranslation(new("Absent", CultureInfo.GetCultureInfo("fr"), null, null), out _));
        source.Fail = true;
        Assert.Throws<IOException>(() => adapter.TryGetTranslation(new("Count", CultureInfo.GetCultureInfo("fr"), null, null), out _));
        Assert.Same(before, CultureInfo.CurrentUICulture);
    }

    [Fact]
    public void GetAllStrings_AdaptadorTipado_EnumeraEFormataReferencia()
    {
        var services = new ServiceCollection();
        services.AddOmniLocalizationResource<StringLocalizerAdapterTests>("en", "en", new Dictionary<string, string> { ["Greeting"] = "Hello {0}" });
        services.AddOmniStringLocalizerAdapter<StringLocalizerAdapterTests>();
        using var provider = services.BuildServiceProvider();
        var localizer = provider.GetRequiredService<IStringLocalizer<StringLocalizerAdapterTests>>();
        Assert.Equal("Hello Ana", localizer["Greeting", "Ana"].Value);
        Assert.Equal("Hello {0}", localizer["Greeting", Array.Empty<object>()].Value);
        Assert.Single(localizer.GetAllStrings(true));
        Assert.True(localizer["Absent"].ResourceNotFound);
    }
}
