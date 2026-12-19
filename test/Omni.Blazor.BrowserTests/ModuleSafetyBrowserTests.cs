using Microsoft.Playwright;
using Xunit;

namespace Omni.Blazor.BrowserTests;

public sealed class ModuleSafetyBrowserTests
{
    [Fact]
    public async Task DataModule_HtmlTecladoEDescarte_RespeitaLimitesNoChromium()
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx"))) root = root.Parent;
        Assert.NotNull(root);
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        var page = await browser.NewPageAsync();
        var errors = new List<string>();
        page.PageError += (_, error) => errors.Add(error);
        await page.RouteAsync("http://omni-tests.local/**", async route =>
        {
            string name = new Uri(route.Request.Url).AbsolutePath.TrimStart('/');
            if (name is "omni-data.js" or "omni-module.js" or "omni-html-sanitizer.js")
                await route.FulfillAsync(new() { ContentType = "text/javascript", Body = await File.ReadAllTextAsync(Path.Combine(root.FullName, "src/Omni.Blazor/wwwroot/js/modules", name)) });
            else
                await route.FulfillAsync(new() { ContentType = "text/html", Body = "<!doctype html><div id='editor' contenteditable='true'></div><table id='grid'><tbody><tr tabindex='0' data-omni-grid-row-index='0'><td><input id='field'></td></tr></tbody></table>" });
        });
        await page.GotoAsync("http://omni-tests.local/");
        await page.EvaluateAsync("async () => { window.module = await import('/omni-data.js'); }");
        await page.EvaluateAsync("() => module.invoke('htmlEditorSetHtml', [document.querySelector('#editor'), '<a href=\"javascript&colon;window.executed=1\">open</a>'])");
        var resize = await page.EvaluateAsync<int[]>(
            """
            async () => {
              const pane = document.body.appendChild(document.createElement('div'));
              pane.id = 'pane';
              const cell = pane.appendChild(document.createElement('div'));
              cell.id = 'cell';
              let calls = 0;
              const start = () => module.invoke('ganttStartColumnResize',
                ['pane', 'cell', '--width', { invokeMethodAsync: async () => calls++ }, 0, 0, 60]);
              start();
              window.dispatchEvent(new Event('blur'));
              const afterBlur = +document.body.classList.contains('omni-grid-resizing');
              start();
              pane.remove();
              await Promise.resolve();
              const afterRemoval = +document.body.classList.contains('omni-grid-resizing');
              document.dispatchEvent(new MouseEvent('mouseup'));
              const stale = calls;
              document.body.appendChild(pane);
              start();
              document.dispatchEvent(new MouseEvent('mouseup'));
              return [afterBlur, afterRemoval, stale, calls];
            }
            """);
        Assert.Equal(new[] { 0, 0, 0, 1 }, resize);
        Assert.Equal("#", await page.Locator("#editor a").GetAttributeAsync("href"));
        await page.Locator("#editor").EvaluateAsync("element => element.contentEditable = 'false'");
        await page.Locator("#editor a").ClickAsync();
        Assert.Equal(0, await page.EvaluateAsync<int>("window.executed || 0"));

        await page.EvaluateAsync("() => module.invoke('gridConfigureKeyboardNavigation', ['grid', true])");
        await page.Locator("#field").FillAsync("AB");
        await page.Locator("#field").PressAsync("Home");
        await page.Locator("#field").PressAsync("Space");
        Assert.Equal(" AB", await page.Locator("#field").InputValueAsync());

        var shortcutResults = await page.EvaluateAsync<bool[]>("""
            () => {
              const editor = document.querySelector('#editor');
              const handled = [];
              const receiver = { invokeMethodAsync(method, key) {
                if (method === 'OnShortcut') handled.push(key);
                return Promise.resolve();
              }};
              module.invoke('htmlEditorCreate', [editor, receiver, []]);
              const press = () => {
                const event = new KeyboardEvent('keydown', { code: 'KeyK', ctrlKey: true, cancelable: true });
                editor.dispatchEvent(event);
                return event.defaultPrevented;
              };
              editor.dataset.shortcuts = 'Ctrl+K';
              const registered = press();
              editor.dataset.shortcuts = '';
              const removed = press();
              module.invoke('htmlEditorDestroy', [editor]);
              return [registered, removed, handled.join(',') === 'Ctrl+K'];
            }
            """);
        Assert.Equal(new[] { true, false, true }, shortcutResults);

        int lateCalls = await page.EvaluateAsync<int>("""
            async () => {
              let calls = 0;
              const editor = document.querySelector('#editor');
              editor.contentEditable = 'true';
              module.invoke('htmlEditorCreate', [editor, { invokeMethodAsync() { calls++; return Promise.reject(new Error('disposed')); } }, []]);
              editor.focus();
              document.dispatchEvent(new Event('selectionchange'));
              module.invoke('htmlEditorDestroy', [editor]);
              await new Promise(resolve => setTimeout(resolve, 250));
              return calls;
            }
            """);
        Assert.Equal(0, lateCalls);
        Assert.Empty(errors);
    }
}
