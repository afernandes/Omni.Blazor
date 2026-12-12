using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Omni.Blazor.Architecture;

internal static class ComponentRules
{
    public static IEnumerable<(string Id, int Line)> Inspect(string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        foreach (var node in root.DescendantNodes())
        {
            var id = node switch
            {
                PropertyDeclarationSyntax property when HasAttribute(property, "Parameter") &&
                    !property.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                        || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)) => "OMNI001",
                PropertyDeclarationSyntax property when HasAttribute(property, "Inject") &&
                    property.Type.ToString().TrimEnd('?').Split('.').Last() == "IJSRuntime" => "OMNI002",
                MethodDeclarationSyntax method when method.Modifiers.Any(SyntaxKind.AsyncKeyword) &&
                    method.ReturnType.ToString() == "void" => "OMNI004",
                MemberAccessExpressionSyntax member when member.Name.Identifier.ValueText is "Now" or "Today" &&
                    member.Expression.ToString().Split('.').Last() is "DateTime" or "DateTimeOffset" => "OMNI009",
                _ => null
            };
            if (id is not null)
                yield return (id, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
        }
    }

    private static bool HasAttribute(PropertyDeclarationSyntax property, string name) =>
        property.AttributeLists.SelectMany(list => list.Attributes)
            .Any(attribute => attribute.Name.ToString().Split('.').Last() is var value &&
                (value == name || value == name + "Attribute"));
}
