using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Omni.Localization.Tests;

public sealed class PluralRulesTests
{
    [Fact]
    public void GetCategory_AmostrasOficiaisCldr48_CorrespondeCategoriaPublicada()
    {
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "cldr-plural-samples.tsv")))
        {
            string[] sample = line.Split('\t');
            var culture = CultureInfo.GetCultureInfo(sample[0]);
            decimal number = decimal.Parse(sample[1], CultureInfo.InvariantCulture);
            var expected = Enum.Parse<OmniPluralCategory>(sample[2]);
            var actual = OmniPluralRules.GetCategory(culture, number);
            Assert.True(actual == expected, $"CLDR {sample[0]} {sample[1]}: expected {expected}, actual {actual}");
        }
    }

    [Theory]
    [InlineData("pt-BR", "0", OmniPluralCategory.One)]
    [InlineData("pt-BR", "1.5", OmniPluralCategory.One)]
    [InlineData("fr", "1.5", OmniPluralCategory.One)]
    [InlineData("pt-PT", "0", OmniPluralCategory.Other)]
    [InlineData("pt-AO", "0", OmniPluralCategory.Other)]
    [InlineData("en", "1.0", OmniPluralCategory.Other)]
    [InlineData("fr", "1000000", OmniPluralCategory.Many)]
    public void GetCategory_DecimaisEVariantes_RespeitaRegraRegional(string name, string value, OmniPluralCategory expected)
        => Assert.Equal(expected, OmniPluralRules.GetCategory(CultureInfo.GetCultureInfo(name), decimal.Parse(value, CultureInfo.InvariantCulture)));

    [Fact]
    public void Plural_CatalogoFrancesAusente_UsaCategoriaDaTraducaoInglesa()
    {
        var services = new ServiceCollection();
        services.AddOmniLocalizationResource<PluralRulesTests>("en", "en", new Dictionary<string, string>
        { ["items.One"] = "one item", ["items.Other"] = "many items" });
        using var provider = services.BuildServiceProvider();
        var localizer = provider.GetRequiredService<IOmniLocalizer<PluralRulesTests>>();
        Assert.Equal("many items", localizer.Plural("items", 0, CultureInfo.GetCultureInfo("fr")));
    }
}
