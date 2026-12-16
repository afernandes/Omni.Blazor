using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.Language;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Omni.Blazor.ManifestGen.Tests;

public sealed class NativeControlTests
{
    // The SDK exposes the parser but keeps syntax node traversal internal.
    // Fail on incompatible SDK updates rather than silently skipping the guard.
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
    private static readonly PropertyInfo Root = typeof(RazorSyntaxTree).GetProperty("Root", Flags)!;
    private static readonly MethodInfo Children = Root.PropertyType.GetMethod("ChildNodes", Flags)!;
    private static readonly PropertyInfo Span = Root.PropertyType.GetProperty("Span", Flags)!;
    private static readonly MethodInfo SyntaxTree = typeof(RazorCodeDocument).GetMethod("GetRequiredSyntaxTree", Flags)!;
    private readonly RazorProjectEngine _engine = RazorProjectEngine.Create(
        RazorConfiguration.Default, RazorProjectFileSystem.Create(Directory.GetCurrentDirectory()), _ => { });

    [Fact]
    public void Scan_DemoAndTemplates_OnlyDocumentedControlsRemain()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "Omni.Blazor.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        var baseline = Path.Combine(root.FullName, "test", "Omni.Blazor.ManifestGen.Tests", "native-controls.tsv");
        var allowed = new List<string>();
        foreach (var line in File.ReadLines(baseline))
        {
            var fields = line.Split('\t');
            Assert.Equal(3, fields.Length);
            Assert.False(string.IsNullOrWhiteSpace(fields[2]), line);
            allowed.Add(fields[0] + "\t" + fields[1]);
        }

        var failures = new List<string>();
        foreach (var app in new[] { "Forneria.Demo", "Omni.Templates" })
        {
            var folder = Path.Combine(root.FullName, "src", app);
            foreach (var file in Directory.EnumerateFiles(folder, "*.razor", SearchOption.AllDirectories))
            {
                var path = Path.GetRelativePath(root.FullName, file).Replace('\\', '/');
                if (path.Contains("/obj/") || path.Contains("/bin/"))
                    continue;
                foreach (var (line, tag) in Scan(File.ReadAllText(file), path))
                {
                    if (!allowed.Remove(path + "\t" + tag))
                        failures.Add($"{path}:{line} use um componente Omni ou documente a exceção: {tag}");
                }
            }
        }

        failures.AddRange(allowed.Select(entry => $"Remova a exceção obsoleta: {entry}"));
        Assert.True(failures.Count == 0, string.Join(Environment.NewLine, failures));
    }

    [Fact]
    public void Scan_MixedRazor_ReportsOnlyRenderedControlsIncludingDuplicates()
    {
        const string source = """
            @* <button> *@
            <!-- <input> -->
            <OmniButton Text="OK" />
            <button
              type="button">OK</button><button type="button">OK</button>
            @if (visible) { <SELECT></SELECT><span @onclick="Go">Go</span> }
            @code { string example = "<textarea></textarea>"; }
            """;
        var results = Scan(source, "Sample.razor").ToArray();
        Assert.Equal(4, results.Length);
        Assert.Equal(4, results[0].Line);
        Assert.Equal(results[0].Tag, results[1].Tag);
        Assert.Contains("<SELECT>", results.Select(r => r.Tag));
    }

    private IEnumerable<(int Line, string Tag)> Scan(string source, string path)
    {
        var document = _engine.Process(RazorSourceDocument.Create(source, path), RazorFileKind.Component, [], []);
        var tree = (RazorSyntaxTree)SyntaxTree.Invoke(document, null)!;
        var text = SourceText.From(source);
        foreach (var span in StartTags(Root.GetValue(tree)!))
        {
            var tag = Regex.Replace(text.ToString(span).Trim(), @"\s+", " ");
            if (Regex.IsMatch(tag, @"^<(button|input|select|textarea|progress|meter)(?=[ />])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                || Regex.IsMatch(tag, @"^<(div|span) (?:.* )?@?onclick\s*=", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                yield return (text.Lines.GetLinePosition(span.Start).Line + 1, tag);
        }
    }

    private static IEnumerable<TextSpan> StartTags(object node)
    {
        if (node.GetType().Name == "MarkupStartTagSyntax")
            yield return (TextSpan)Span.GetValue(node)!;
        foreach (var child in (IEnumerable)Children.Invoke(node, null)!)
            foreach (var span in StartTags(child))
                yield return span;
    }
}
