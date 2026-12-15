using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Services;

public sealed class ThemeDefinitionTests
{
    private const string Legacy = """
        {"accent":"#115e59","foreground":"#ffffff","surface":"#f0fdfa","text":"#134e4a","radius":12,"gap":16}
        """;

    [Fact]
    public void TryParse_LegacyAndVersionedFormats_PreserveValues()
    {
        var basic = ThemeDefinition.Default;
        var advanced = ThemeDefinition.Create("#1847b9", "#ffffff", "#f0fdfa", "#134e4a",
            27, 29, "mono", 21, 225, 36, 19, 3, 19, "linear");
        foreach (var expected in new[] { basic, advanced })
        {
            var json = expected.ToJson();
            Assert.True(ThemeDefinition.TryParse(json, out var restored));
            Assert.Equal(expected, restored);
            Assert.True(ThemeDefinition.TryParse(json.Replace("\"version\": 1,", ""), out restored));
            Assert.Equal(expected, restored);
        }
        Assert.True(ThemeDefinition.TryParse(Legacy, out var migrated));
        Assert.Equal(basic, migrated);
    }

    [Fact]
    public void TryParse_InvalidContent_RejectsBeforeRendering()
    {
        var json = ThemeDefinition.Default.ToJson();
        Assert.False(ThemeDefinition.TryParse(json.Replace("version\": 1", "version\": 2"), out _));
        Assert.False(ThemeDefinition.TryParse(json.Replace("#115e59", "red;}a{"), out _));
        Assert.False(ThemeDefinition.TryParse(json.Replace("system", "inherit"), out _));
        Assert.False(ThemeDefinition.TryParse(json.Replace("150", "151"), out _));
        Assert.False(ThemeDefinition.TryParse(Legacy.Replace("{", "{\"gap\":16,"), out _));
        Assert.False(ThemeDefinition.TryParse(Legacy.Replace("gap", "missing"), out _));
        Assert.False(ThemeDefinition.TryParse(Legacy.Replace("16", "null"), out _));
        Assert.Throws<ArgumentException>(() => ThemeDefinition.Default.ToCss("a{}"));
    }

    [Theory]
    [InlineData("#2563eb", "#ffffff")]
    [InlineData("#d97706", "#18181b")]
    [InlineData("#000000", "#ffffff")]
    [InlineData("#FFFFFF", "#000000")]
    public void Hover_ValidPrimary_KeepsContrastAndChangesColor(string accent, string foreground)
    {
        var theme = ThemeDefinition.Create(accent, foreground, "#ffffff", "#111111",
            8, 16, "system", 8, 150, 18, 14, 1, 8, "ease");
        Assert.True(theme.ButtonContrast >= 4.5);
        Assert.True(theme.HoverContrast >= 4.5);
        Assert.NotEqual(accent.ToLowerInvariant(), theme.Hover);
        Assert.Contains($"--omni-accent-hover: {theme.Hover};", theme.ToCss());
        Assert.Equal("#000000", theme.Focus);
    }
}
