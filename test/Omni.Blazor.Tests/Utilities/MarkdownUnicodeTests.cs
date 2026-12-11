namespace Omni.Blazor.Tests.Utilities;

public sealed class MarkdownUnicodeTests
{
    [Theory]
    [InlineData("\uE0000\uE001")]
    [InlineData("\uE000999999999999999999999999\uE001")]
    [InlineData("\uE000u\uE001\uE002")]
    [InlineData("texto \uE0000\uE001 **negrito**")]
    public void ToHtml_MarcadoresPrivados_PreservaTextoSemInterpretarComoToken(string text)
    {
        string html = MarkdownRenderer.ToHtml(text);
        Assert.Contains(text.Replace("**negrito**", "<strong>negrito</strong>"), html);
    }

    [Fact]
    public void ToHtml_MarcadoresEmCodigo_PreservaCaracteresOriginais()
    {
        Assert.Equal("<p><code>\uE0000\uE001\uE002</code></p>\n", MarkdownRenderer.ToHtml("`\uE0000\uE001\uE002`"));
    }
}
