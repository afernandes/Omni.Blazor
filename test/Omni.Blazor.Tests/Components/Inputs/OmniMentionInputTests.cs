using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class OmniMentionInputTests : TestContextBase
{
    [Fact]
    public async Task OnMentionTextChanged_TextoVazio_NaoConsultaProvider()
    {
        var view = Render<OmniMentionInput>();
        await view.InvokeAsync(() => view.Instance.OnMentionTextChanged("", 0));
        Assert.Empty(view.FindAll("[role=option]"));
    }

    [Fact]
    public async Task OnMentionKey_EscapeDuranteConsulta_DescartaRespostaAtrasada()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var response = new TaskCompletionSource<OmniItemsPage<MentionItem>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var view = Render<OmniMentionInput>(p => p.Add(x => x.ItemsProvider, async (_, _) => { started.SetResult(); return await response.Task; }));
        var pending = view.InvokeAsync(() => view.Instance.OnMentionTextChanged("@An", 3));
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await view.InvokeAsync(() => view.Instance.OnMentionKey("Escape"));
        response.SetResult(new([new("u1", "Ana")], 1));
        await pending;
        Assert.Empty(view.FindAll("[role=option]"));
    }

    [Fact]
    public async Task OnMentionTextChanged_ConsultaComCursor_UsaTrechoAntesDoCursor()
    {
        string? query = null;
        var view = Render<OmniMentionInput>(p => p.Add(x => x.ItemsProvider, (request, _) => { query = request.Search; return ValueTask.FromResult(new OmniItemsPage<MentionItem>([new("u1", "Ana")], 1)); })
            .Add(x => x.Class, "custom").Add(x => x.Style, "margin:1px").AddUnmatched("data-test", "mention"));
        await view.InvokeAsync(() => view.Instance.OnMentionTextChanged("Olá @An texto depois", 7));
        Assert.Equal("An", query);
        Assert.Single(view.FindAll("[role=option]"));
        Assert.EndsWith("custom", view.Find(".omni-mention-input").ClassName);
    }

    [Fact]
    public async Task OnMentionTextChanged_Email_NaoAbreSugestoes()
    {
        int calls = 0;
        var view = Render<OmniMentionInput>(p => p.Add(x => x.ItemsProvider, (_, _) => { calls++; return ValueTask.FromResult(new OmniItemsPage<MentionItem>([], 0)); }));
        await view.InvokeAsync(() => view.Instance.OnMentionTextChanged("ana@example", 11));
        Assert.Equal(0, calls);
        Assert.Empty(view.FindAll("[role=option]"));
    }
}
