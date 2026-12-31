using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Omni.Blazor.BrowserTests;

[Collection(BrowserCollection.Name)]
public sealed class NotificationBrowserTests(BrowserFixture fixture)
{
    [Fact]
    public async Task Pause_PointerAndFocusOV26_ResumesOnlyAfterBothLeave()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        var trigger = page.GetByRole(AriaRole.Button, new() { Name = "2 segundos", Exact = true });
        await trigger.ClickAsync();
        var toast = page.Locator(".omni-toast");
        var progress = toast.Locator(".omni-toast-progress > div");
        await toast.HoverAsync();
        await Expect(progress).ToHaveCSSAsync("animation-play-state", "paused");
        await toast.Locator("button").FocusAsync();
        await page.Mouse.MoveAsync(1, 1);
        await Expect(progress).ToHaveCSSAsync("animation-play-state", "paused");
        await trigger.FocusAsync();
        await Expect(toast).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Announce_MixedSeverityOV27_LabelsEachDismissal()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        await page.GetByRole(AriaRole.Button, new() { Name = "10 segundos", Exact = true }).ClickAsync();
        await Persistent(page).ClickAsync();
        var status = page.Locator(".omni-toast[role=status]");
        var alert = page.Locator(".omni-toast[role=alert]");
        await Expect(status).ToHaveAttributeAsync("aria-live", "polite");
        // The alert role is implicitly assertive. Redundant live regions can double announce.
        await Expect(alert).ToHaveAttributeAsync("aria-atomic", "true");
        Assert.Null(await alert.GetAttributeAsync("aria-live"));
        await Expect(alert.Locator("button")).ToHaveAccessibleNameAsync(new System.Text.RegularExpressions.Regex("Persistente"));
        var audit = await page.Locator(".omni-toast-host").RunAxe();
        Assert.Empty(audit.Violations ?? []);
    }

    [Fact]
    public async Task Review_KeyboardActionOV28_CancelPreservesToastAndRestoresFocus()
    {
        await using var context = await fixture.CreateContextAsync();
        var page = await OpenAsync(context);
        await page.GetByRole(AriaRole.Button, new() { Name = "Solicitar revisão" }).ClickAsync();
        var action = page.Locator(".omni-toast-action");
        await action.PressAsync("Enter");
        for (var cycle = 0; cycle < 4; cycle++)
        {
            await Expect(page.Locator(".omni-dialog")).ToHaveCountAsync(1);
            await page.Locator(".omni-dialog [data-omni-cancel]").ClickAsync();
            await Expect(action).ToBeFocusedAsync();
            await page.Keyboard.PressAsync("Space");
        }
        await page.Locator(".omni-dialog [data-omni-default]").ClickAsync();
        await Expect(page.Locator(".omni-toast")).ToHaveCountAsync(0);
        await Expect(page.Locator(".omni-dialog")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(320, 480)]
    [InlineData(740, 320)]
    public async Task Confirm_CrowdedViewportOV28_ModalReceivesClickAboveStack(int width, int height)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: height);
        var page = await OpenAsync(context);
        await page.GetByRole(AriaRole.Button, new() { Name = "Solicitar revisão" }).ClickAsync();
        await Persistent(page).EvaluateAsync("el => { for (let i = 0; i < 5; i++) el.click(); }");
        var stack = page.Locator(".omni-toast");
        await Expect(stack).ToHaveCountAsync(6);
        await page.Locator(".omni-toast-action").PressAsync("Enter");
        await page.Locator(".omni-dialog [data-omni-default]").ClickAsync();
        await Expect(page.Locator(".omni-dialog")).ToHaveCountAsync(0);
        await Expect(stack).ToHaveCountAsync(5);
        await stack.First.Locator(".omni-toast-close").ClickAsync();
        await Expect(stack).ToHaveCountAsync(4);
    }

    [Theory]
    [InlineData(320, 480)]
    [InlineData(740, 320)]
    public async Task Stack_ManyMessagesOV28_KeepsLastDismissalReachable(int width, int height)
    {
        await using var context = await fixture.CreateContextAsync(width: width, height: height);
        var page = await OpenAsync(context);
        await Persistent(page).EvaluateAsync("el => { for (let i = 0; i < 8; i++) el.click(); }");
        var stack = page.Locator(".omni-toast-host");
        var closes = stack.Locator(".omni-toast-close");
        await Expect(closes).ToHaveCountAsync(8);
        await closes.Last.ScrollIntoViewIfNeededAsync();
        await Expect(closes.Last).ToBeInViewportAsync(new() { Ratio = 0.99f });
        await closes.Last.ClickAsync();
        await Expect(closes).ToHaveCountAsync(7);
        Assert.True(await stack.EvaluateAsync<bool>("el => el.scrollWidth <= el.clientWidth + 1 && el.clientHeight < innerHeight"));
    }

    private static ILocator Persistent(IPage page) =>
        page.GetByRole(AriaRole.Button, new() { Name = "Persistente (até clicar)", Exact = true });

    private async Task<IPage> OpenAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{fixture.BaseUrl}/showcase/notification");
        await BrowserFixture.WaitForNavigationFocusAsync(page);
        return page;
    }
}
