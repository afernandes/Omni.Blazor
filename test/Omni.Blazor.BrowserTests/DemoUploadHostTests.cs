using System.Net;
using System.Text.Json;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class DemoUploadHostTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Upload_CancelDuringTransfer_AllowsNewConfirmedBatch()
    {
        if (Environment.GetEnvironmentVariable("OMNI_BROWSER_HOST") == "wasm" || fixture.ServesPreparedSite)
            Assert.Skip("Requires the ASP.NET Core demo host.");

        await using var host = new BrowserFixture();
        await host.StartUploadHostAsync("Development");
        await using var context = await fixture.CreateContextAsync();
        var page = await BrowserFixture.NewPageAsync(context);
        await page.GotoAsync($"{host.BaseUrl}/showcase/upload");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        var zone = page.Locator(".omni-upload").Filter(new() { HasText = "Envia mesmo" });
        var picker = zone.Locator("input[type=file]:not([disabled])");
        var file = new FilePayload { Name = "pending.pdf", MimeType = "application/pdf", Buffer = new byte[4096 * 1024] };
        "%PDF-1.4"u8.CopyTo(file.Buffer);
        await picker.SetInputFilesAsync(file);
        var progress = page.GetByRole(AriaRole.Progressbar, new() { Name = "Envio de arquivos" });
        await Expect(progress).ToBeVisibleAsync();
        // Dispatch immediately. Waiting for auto-scroll can let the local transfer finish.
        await page.GetByRole(AriaRole.Button, new() { Name = "Cancelar envio" }).EvaluateAsync("button => button.click()");
        await Expect(page.GetByText("Envio interrompido.", new() { Exact = false })).ToBeVisibleAsync();
        await Expect(progress).ToHaveCountAsync(0);
        await zone.Locator(".omni-upload-file-remove").ClickAsync();
        await picker.SetInputFilesAsync(new FilePayload
        {
            Name = "confirmed.pdf",
            MimeType = "application/pdf",
            Buffer = "%PDF-1.4\n%%EOF"u8.ToArray()
        });
        await Expect(page.Locator("a[href*='/uploads/']")).ToHaveCountAsync(1);
        await Expect(zone.Locator(".omni-upload-file")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Upload_ExplicitOptIn_OnlyDevelopmentAcceptsValidatedBatches(string environment)
    {
        if (Environment.GetEnvironmentVariable("OMNI_BROWSER_HOST") == "wasm"
            || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("OMNI_BROWSER_STATIC_ROOT")))
            Assert.Skip("Requires the ASP.NET Core demo host.");

        await using var host = new BrowserFixture();
        await host.StartUploadHostAsync(environment);
        using var client = new HttpClient { BaseAddress = new Uri(host.BaseUrl) };
        client.DefaultRequestHeaders.ExpectContinue = true;
        var token = Xunit.TestContext.Current.CancellationToken;
        using var missingHeader = await client.PostAsync("api/uploads", null, token);
        Assert.Contains(missingHeader.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
        client.DefaultRequestHeaders.Add("X-Omni-Demo", "upload");

        async Task<HttpResponseMessage> SendAsync(params (string Name, byte[] Bytes)[] files)
        {
            using var form = new MultipartFormDataContent();
            foreach (var file in files)
                form.Add(new ByteArrayContent(file.Bytes), "files", file.Name);
            return await client.PostAsync("api/uploads", form, token);
        }

        byte[] pdf = "%PDF-1.4\n%%EOF"u8.ToArray();
        using var response = await SendAsync(("sample.pdf", pdf));
        if (environment == "Production")
        {
            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed });
            using var unavailable = await client.GetAsync($"uploads/{Guid.NewGuid():N}/0", token);
            Assert.False(unavailable.IsSuccessStatusCode);
            return;
        }

        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        string path = json.RootElement[0].GetProperty("url").GetString()!;
        using var download = await client.GetAsync(path, token);
        Assert.Equal("application/pdf", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal(pdf, await download.Content.ReadAsByteArrayAsync(token));
        using var invalid = await SendAsync(("valid.pdf", pdf), ("wrong.png", pdf));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var oversized = await SendAsync(("large.pdf", new byte[10 * 1024 * 1024 + 1]));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        using var batch = await SendAsync(("one.pdf", new byte[6 * 1024 * 1024]), ("two.pdf", new byte[6 * 1024 * 1024]));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, batch.StatusCode);
    }
}
