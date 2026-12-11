using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Display;

public sealed class OmniDocumentViewerTests : TestContextBase
{
    [Fact]
    public void Render_TextoComMarkup_CodificaConteudo()
    {
        var view = Render<OmniDocumentViewer>(p => p.Add(x => x.Source, new DocumentSource("Documento", DocumentKind.Text, Text: "<script>bad()</script>"))
            .Add(x => x.Class, "custom").Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "document"));
        Assert.Empty(view.FindAll("script"));
        Assert.Contains("<script>", view.Find("pre").TextContent);
        Assert.EndsWith("custom", view.Find("section").ClassName);
    }

    [Fact]
    public void Render_PdfUsaUrlDeScript_RejeitaRecurso()
    {
        var view = Render<OmniDocumentViewer>(p => p.Add(x => x.Source, new DocumentSource("PDF", DocumentKind.Pdf, "javascript:alert(1)")));
        Assert.NotNull(view.Find("[role=alert]"));
        Assert.Empty(view.FindAll("iframe"));
        Assert.Empty(view.FindAll("header button"));
    }

    [Fact]
    public void Render_PdfPermitido_IsolaFrameComSandbox()
    {
        var view = Render<OmniDocumentViewer>(p => p.Add(x => x.Source, new DocumentSource("PDF", DocumentKind.Pdf, "https://example.test/document.pdf")));
        Assert.Equal("allow-downloads", view.Find("iframe").GetAttribute("sandbox"));
        Assert.Equal("PDF", view.Find("iframe").GetAttribute("title"));
    }
}
