using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

public sealed class TemplateGalleryBrowserTests : IAsyncLifetime
{
    private readonly BrowserFixture _host = new();

    public ValueTask InitializeAsync() => _host.StartTemplatesAsync();
    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task OpenAsync(IPage page, string route)
    {
        await page.GotoAsync($"{_host.BaseUrl}/templates/{route}");
        await Expect(page.Locator(".tpl-doc")).ToHaveAttributeAsync("data-interactive", "true");
    }

    [Fact]
    public async Task Source_AllGalleryPages_ExposeMatchingStandaloneRazor()
    {
        await using var context = await _host.CreateContextAsync();
        var page = await context.NewPageAsync();
        string[] routes =
        [
            "account/profile", "admin/audit", "admin/permissions", "admin/roles", "admin/sessions",
            "admin/settings", "admin/users", "auth/consent", "auth/email-confirm", "auth/forgot",
            "auth/lockout", "auth/login", "auth/register", "auth/reset", "auth/session-expired",
            "auth/2fa", "dashboard", "error/403", "error/maintenance", "error/404", "error/500",
            "pricing", "misc/banners", "misc/empty", "shell"
        ];
        foreach (var route in routes)
        {
            await OpenAsync(page, route);
            await page.GetByText("Ver código", new() { Exact = true }).ClickAsync();
            var code = await page.Locator(".tpl-doc-code code").TextContentAsync();
            Assert.NotNull(code);
            Assert.StartsWith($"@page \"/templates/{route}\"", code);
            Assert.DoesNotContain("<button", code);
            Assert.DoesNotContain("TemplateDoc", code);
            Assert.DoesNotContain("tpl-", code);
            if (route == "auth/login")
                Assert.Contains("private void SignIn()", code);
        }
        await page.GotoAsync($"{_host.BaseUrl}/templates/shell/full");
        await Expect(page.Locator(".omni-layout").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Preview_LocalInteractions_UpdatesWithoutExternalServices()
    {
        await using var context = await _host.CreateContextAsync();
        var page = await context.NewPageAsync();
        await OpenAsync(page, "auth/login");
        await page.GetByRole(AriaRole.Button, new() { Name = "Entrar", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Informe e-mail e senha fictícios.")).ToBeVisibleAsync();
        await page.Locator("input[type=email]").FillAsync("teste@example.test");
        await page.Locator("input[type=password]").FillAsync("exemplo");
        await page.GetByRole(AriaRole.Button, new() { Name = "Entrar", Exact = true }).ClickAsync();
        await Expect(page.GetByText("Entrada simulada.", new() { Exact = false })).ToBeVisibleAsync();
        await Expect(page.Locator("input[type=password]")).ToHaveValueAsync("");

        await OpenAsync(page, "admin/users");
        await page.GetByText("Novo usuário", new() { Exact = true }).ClickAsync();
        await page.GetByLabel("Nome do usuário").FillAsync("Usuário Teste");
        await page.GetByLabel("E-mail do usuário").FillAsync("teste@example.test");
        await page.GetByText("Adicionar", new() { Exact = true }).ClickAsync();
        await Expect(page.GetByText("Usuário Teste", new() { Exact = true })).ToBeVisibleAsync();

        await OpenAsync(page, "admin/permissions");
        await page.GetByText("Limpar", new() { Exact = true }).ClickAsync();
        await Expect(page.Locator(".tpl-doc-preview b").First).ToHaveTextAsync("0");
        await page.GetByText("Marcar todas").ClickAsync();
        await page.GetByText("Salvar", new() { Exact = true }).ClickAsync();
        await Expect(page.GetByText("Permissões salvas nesta demonstração.")).ToBeVisibleAsync();
        await OpenAsync(page, "auth/consent");
        var decision = page.Locator(".tpl-doc-preview [role=status]");
        await page.GetByRole(AriaRole.Button, new() { Name = "Negar" }).ClickAsync();
        await Expect(decision).ToContainTextAsync("Acesso negado na simulação");
        await page.GetByRole(AriaRole.Button, new() { Name = "Autorizar" }).ClickAsync();
        await Expect(decision).ToContainTextAsync("Acesso autorizado na simulação");

        await OpenAsync(page, "auth/email-confirm");
        await page.GetByRole(AriaRole.Button, new() { Name = "Simular confirmação" }).ClickAsync();
        await Expect(page.GetByText("Entrar agora")).ToBeVisibleAsync();
        await OpenAsync(page, "auth/forgot");
        await page.GetByText("Enviar link de redefinição").ClickAsync();
        await page.GetByText("Reenviar", new() { Exact = true }).ClickAsync();
        await Expect(page.GetByText("Enviar link de redefinição")).ToBeVisibleAsync();
    }
}
