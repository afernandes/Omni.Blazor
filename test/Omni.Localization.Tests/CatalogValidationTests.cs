namespace Omni.Localization.Tests;

public sealed class CatalogValidationTests
{
    [Fact]
    public void Validate_EnumeracaoUnica_ValidaMesmoSnapshot()
    {
        int enumerations = 0;
        IEnumerable<KeyValuePair<string, string>> Read()
        {
            if (++enumerations != 1) throw new InvalidOperationException("Read twice");
            yield return new("Item", "Valeur {1}");
        }
        var result = OmniTranslationCatalogValidator.Validate("fr", Read(), new Dictionary<string, string> { ["Item"] = "Value {0}" });
        Assert.False(result.IsValid);
        Assert.Single(result.Issues);
        Assert.Contains("[0]", result.Issues[0].Message);
        Assert.Contains("[1]", result.Issues[0].Message);
    }

    [Fact]
    public void Validate_CatalogoIncompletoComErros_ReportaTodosOsProblemas()
    {
        KeyValuePair<string, string>[] entries = [new("", "Empty key"), new("Key", ""), new("Key", "Duplicate"), new("Format", "Bad {"), new("Unknown", "Valid")];
        var result = OmniTranslationCatalogValidator.Validate("fr", entries, new Dictionary<string, string> { ["Required"] = "Required" }, true);
        Assert.False(result.IsValid);
        Assert.Equal(5, result.Issues.Count(x => x.Severity == OmniTranslationCatalogIssueSeverity.Error));
        Assert.Contains(result.Issues, x => x.Key == "Unknown" && x.Severity == OmniTranslationCatalogIssueSeverity.Warning);
        Assert.Contains(result.Issues, x => x.Key == "Required" && x.Severity == OmniTranslationCatalogIssueSeverity.Error);
        Assert.Throws<ArgumentException>(() => new OmniTranslationCatalog<CatalogValidationTests>("fr", entries));
    }

    [Theory]
    [InlineData("Count.Few", "{0} articles", true)]
    [InlineData("Count.Many", "{1} articles", false)]
    [InlineData("Literal", "{{texte}} {0,5:N2}", true)]
    [InlineData("Literal", "texte", false)]
    public void Validate_PluraisEFormatacao_PreservaIndices(string key, string value, bool valid)
    {
        var result = OmniTranslationCatalogValidator.Validate("fr", [new(key, value)], new Dictionary<string, string> { ["Count.Other"] = "{0} items", ["Literal"] = "{{literal}} {0}" });
        Assert.Equal(valid, result.IsValid);
    }
}
