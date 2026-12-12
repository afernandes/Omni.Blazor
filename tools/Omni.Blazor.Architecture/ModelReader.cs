using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Omni.Blazor.Architecture;

internal static class ModelReader
{
    public static string Extract(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        if (root.ContainsDiagnostics)
            throw new ArgumentException("Expected valid C# source.");

        var type = root.DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Single(t => t is ClassDeclarationSyntax or RecordDeclarationSyntax);
        var fields = type.Members.OfType<PropertyDeclarationSyntax>()
            .Where(p => p.Modifiers.Any(SyntaxKind.PublicKeyword) && !p.Modifiers.Any(SyntaxKind.StaticKeyword)
                && p.Identifier.ValueText != "Id" && p.Type.ToString() is "string" or "string?"
                && p.AccessorList is { } accessors
                && accessors.Accessors.Any(a => a.IsKind(SyntaxKind.GetAccessorDeclaration) && a.Modifiers.Count == 0)
                && accessors.Accessors.Any(a => a.IsKind(SyntaxKind.SetAccessorDeclaration) && a.Modifiers.Count == 0))
            .Select(p => p.Identifier.ValueText).ToArray();
        if (fields.Length == 0)
            throw new ArgumentException("No public read/write string properties found.");
        return JsonSerializer.Serialize(new { name = type.Identifier.ValueText, fields });
    }
}
