using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Omni.Localization.Json;

namespace Omni.Localization.Tests;

public sealed class JsonCatalogTests
{
    [Theory]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"culture\":1,\"texts\":{}}")]
    [InlineData("{\"culture\":\"en\",\"texts\":[]}")]
    [InlineData("{\"culture\":\"en\",\"texts\":{\"value\":false}}")]
    [InlineData("{\"culture\":\"en\",\"texts\":{\"value\":null}}")]
    [InlineData("{\"culture\":\"en\",\"texts\":{\"a__b\":\"one\",\"a\":{\"b\":\"two\"}}}")]
    public void Parse_ContratoInvalido_RejeitaDocumento(string json)
        => Assert.Throws<JsonException>(() => OmniJsonTranslationCatalog.Parse<JsonCatalogTests>(Encoding.UTF8.GetBytes(json)));

    [Fact]
    public void Parse_StreamComArray_MantemStreamAbertoEChavesDeterministicas()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("""{"culture":"en","texts":{"steps":["One",{"label":"Two"}]}}"""));
        var catalog = OmniJsonTranslationCatalog.Parse<JsonCatalogTests>(stream, 17);
        Assert.True(stream.CanRead);
        Assert.Equal(17, catalog.Priority);
        Assert.Equal("One", catalog.Translations["steps__0"]);
        Assert.Equal("Two", catalog.Translations["steps__1__label"]);
    }

    [Fact]
    public void AddOmniJsonTranslations_CatalogoEmBytes_ResolveRecursoTipado()
    {
        var services = new ServiceCollection();
        services.AddOmniLocalizationResource<JsonCatalogTests>("en", "en", new Dictionary<string, string> { ["Title"] = "Default" });
        services.AddOmniJsonTranslations<JsonCatalogTests>(Encoding.UTF8.GetBytes("""{"culture":"fr","texts":{"Title":"Titre"}}"""));
        using var provider = services.BuildServiceProvider();
        Assert.Equal("Titre", provider.GetRequiredService<IOmniLocalizer<JsonCatalogTests>>().Localize("Title", CultureInfo.GetCultureInfo("fr")).Value);
    }
}
