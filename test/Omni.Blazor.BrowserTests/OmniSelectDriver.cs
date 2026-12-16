using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

internal static class OmniSelectDriver
{
    public static async Task ChooseAsync(this ILocator trigger, string text)
    {
        await trigger.ClickAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await trigger.Locator("..").GetByRole(AriaRole.Option, new() { Name = text, Exact = true }).ClickAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await Assertions.Expect(trigger).ToContainTextAsync(text);
    }
}
