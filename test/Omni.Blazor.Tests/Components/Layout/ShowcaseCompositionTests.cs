namespace Omni.Blazor.Tests.Components.Layout;

public sealed class ShowcaseCompositionTests
{
    [Fact]
    public void Composition_ThemeAndBuilderScreens_UseLibraryControls()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Omni.Blazor.slnx")))
            directory = directory.Parent;
        Assert.NotNull(directory);

        var showcase = Path.Combine(directory.FullName, "src", "Forneria.Demo", "Forneria.Demo.Pages", "Pages", "Showcase");
        var foundations = Path.Combine(showcase, "Foundations");
        var screens = Directory.EnumerateFiles(foundations, "Theme*.razor")
            .Concat(Directory.EnumerateFiles(Path.Combine(foundations, "Prebuilts"), "*.razor"))
            .Append(Path.Combine(foundations, "LayoutBuilder.razor"))
            .Append(Path.Combine(foundations, "PrebuiltCatalog.razor"))
            .Append(Path.Combine(showcase, "Navigation", "WireframesPage.razor"));

        foreach (var screen in screens)
        {
            var markup = File.ReadAllText(screen);
            Assert.False(System.Text.RegularExpressions.Regex.IsMatch(markup,
                @"(?i)<(?:select|option|input|textarea|button|meter|progress)\b"), screen);
        }
    }
}
