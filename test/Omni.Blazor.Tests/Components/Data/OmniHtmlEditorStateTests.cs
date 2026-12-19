using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public sealed class OmniHtmlEditorStateTests : TestContextBase
{
    [Fact]
    public async Task ExecuteCommandAsync_DisposedWhileExecuting_DoesNotPublishResult()
    {
        JSInterop.Setup<OmniHtmlEditorCommandState>("omniBlazor.htmlEditorExec", _ => true)
            .SetResult(new OmniHtmlEditorCommandState { Html = "late" });
        var changes = 0;
        OmniHtmlEditor? editor = null;
        var cut = Render<OmniHtmlEditor>(p => p
            .Add(c => c.Execute, async _ => await editor!.DisposeAsync())
            .Add(c => c.ValueChanged, _ => { changes++; }));
        editor = cut.Instance;
        await cut.InvokeAsync(() => editor.ExecuteCommandAsync("bold"));
        int calls = JSInterop.Invocations.Count;
        await editor.FocusAsync();
        await editor.SaveSelectionAsync();
        await editor.RestoreSelectionAsync();
        Assert.Equal(calls, JSInterop.Invocations.Count);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void OnAfterRenderAsync_CargaInicialPendente_BloqueiaEdicaoAteHtmlEstarPronto()
    {
        var initialHtml = JSInterop.SetupVoid("omniBlazor.htmlEditorSetHtml", _ => true);
        var editor = Render<OmniHtmlEditor>(p => p.Add(x => x.Value, "original"));
        Assert.Equal("false", editor.Find(".omni-he-content").GetAttribute("contenteditable"));
        initialHtml.SetVoidResult();
        editor.WaitForAssertion(() => Assert.Equal("true", editor.Find(".omni-he-content").GetAttribute("contenteditable")));
    }

    [Fact]
    public async Task SetParametersAsync_ValorExternoInalterado_PreservaRascunho()
    {
        var editor = Render<OmniHtmlEditor>(p => p.Add(x => x.Value, "original"));
        await editor.InvokeAsync(() => editor.Instance.OnContentChanged("digitado"));
        int previous = JSInterop.Invocations.Count;
        editor.Render(p => p.Add(x => x.Value, "original"));
        Assert.DoesNotContain(JSInterop.Invocations.Skip(previous), x => x.Identifier.EndsWith("htmlEditorSetHtml", StringComparison.Ordinal));
    }

    [Fact]
    public void SetParametersAsync_ModoExternoAlterado_AtualizaVista()
    {
        var editor = Render<OmniHtmlEditor>();
        editor.Render(p => p.Add(x => x.Mode, HtmlEditorMode.Source));
        Assert.Single(editor.FindAll("textarea.omni-he-source"));
    }

    [Fact]
    public void SetParametersAsync_ValorExternoNoModoFonte_AtualizaTexto()
    {
        var editor = Render<OmniHtmlEditor>(p => p.Add(x => x.Mode, HtmlEditorMode.Source).Add(x => x.Value, "antigo"));
        editor.Render(p => p.Add(x => x.Value, "novo"));
        Assert.Equal("novo", editor.Find("textarea").GetAttribute("value"));
    }
}
