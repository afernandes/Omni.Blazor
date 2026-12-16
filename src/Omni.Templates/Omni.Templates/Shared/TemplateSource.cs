namespace Omni.Templates.Shared;

/// <summary>Builds a standalone example from the same files compiled into the gallery.</summary>
internal static class TemplateSource
{
    public static string Read(string name)
    {
        var shell = name is "AppShellTemplate" or "AppShellFullTemplate";
        var file = shell ? "AppShell" : name;
        var markup = Resource(file + ".razor") ?? throw new InvalidOperationException(file);
        var route = shell ? $"@page \"/templates/shell{(name == "AppShellFullTemplate" ? "/full" : "")}\""
            : markup.Split('\n')[0].Trim();
        var start = shell ? markup.IndexOf("<OmniLayout>", StringComparison.Ordinal)
            : markup.IndexOf('>', markup.IndexOf("<TemplateDoc ", StringComparison.Ordinal)) + 1;
        var end = shell ? markup.Length : markup.LastIndexOf("</TemplateDoc>", StringComparison.Ordinal);
        var body = markup[start..end].Trim();
        var code = Resource(file + ".razor.cs");
        if (code is not null)
            body += "\n\n@code " + code[code.IndexOf('{')..].Trim();

        return $"{route}\n@using Microsoft.AspNetCore.Components.Routing\n@using Omni.Blazor.Components\n@using Omni.Blazor.Models\n\n{body}";
    }

    private static string? Resource(string name)
    {
        using var stream = typeof(TemplateSource).Assembly.GetManifestResourceStream($"Templates.{name}");
        if (stream is null) return null;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
