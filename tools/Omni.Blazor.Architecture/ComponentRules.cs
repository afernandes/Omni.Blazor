using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Omni.Blazor.Architecture;

internal static class ComponentRules
{
    public static IEnumerable<(string Id, int Line)> Inspect(string source, bool generated = false)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetRoot();
        foreach (var node in root.DescendantNodes())
        {
            var id = node switch
            {
                PropertyDeclarationSyntax property when !generated && HasAttribute(property, "Parameter") &&
                    !property.GetLeadingTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
                        || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)) => "OMNI001",
                PropertyDeclarationSyntax property when HasAttribute(property, "Inject") &&
                    property.Type.ToString().TrimEnd('?').Split('.').Last() == "IJSRuntime" => "OMNI002",
                PropertyDeclarationSyntax { Identifier.ValueText: "RootCss", ExpressionBody.Expression: var css }
                    when css is InterpolatedStringExpressionSyntax or BinaryExpressionSyntax => "OMNI003",
                MethodDeclarationSyntax method when method.Modifiers.Any(SyntaxKind.AsyncKeyword) &&
                    method.ReturnType.ToString() == "void" => "OMNI004",
                ObjectCreationExpressionSyntax creation when IsDiscardedResource(creation) => "OMNI005",
                InvocationExpressionSyntax invocation when BypassesBinding(invocation) => "OMNI006",
                MethodDeclarationSyntax renderer when generated && MissingAttributes(renderer) => "OMNI007",
                ForEachStatementSyntax loop when generated && MissingKey(loop) => "OMNI008",
                MemberAccessExpressionSyntax member when member.Name.Identifier.ValueText is "Now" or "Today" &&
                    member.Expression.ToString().Split('.').Last() is "DateTime" or "DateTimeOffset" => "OMNI009",
                InvocationExpressionSyntax attribute when generated && HasLiteralLabel(attribute) => "OMNI010",
                _ => null
            };
            if (id is not null)
                yield return (id, node.GetLocation().GetMappedLineSpan().StartLinePosition.Line + 1);
        }
    }

    private static bool IsDiscardedResource(ObjectCreationExpressionSyntax creation) =>
        creation.Parent is ExpressionStatementSyntax or AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: "_" } }
            && creation.Type.ToString().Split('.').Last() is "Timer" or "CancellationTokenSource" or "PeriodicTimer";

    private static bool BypassesBinding(InvocationExpressionSyntax call) =>
        call.Expression is MemberAccessExpressionSyntax
        {
            Expression: IdentifierNameSyntax { Identifier.ValueText: "ValueChanged" },
            Name.Identifier.ValueText: "InvokeAsync"
        } && call.Ancestors().OfType<ClassDeclarationSyntax>().Any(c =>
            c.BaseList?.Types.Any(t => t.Type.ToString().StartsWith("FormComponent<", StringComparison.Ordinal)) == true);

    private static bool MissingAttributes(MethodDeclarationSyntax method)
    {
        if (method.Identifier.ValueText != "BuildRenderTree" || method.Body is null) return false;
        var calls = method.Body.Statements.OfType<ExpressionStatementSyntax>()
            .Select(statement => statement.Expression).OfType<InvocationExpressionSyntax>()
            .Select(call => (call.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.ValueText)
            .ToArray();
        return calls.FirstOrDefault(c => c is "OpenElement" or "OpenComponent") == "OpenElement"
            && !calls.TakeWhile(c => c != "CloseElement").Contains("AddMultipleAttributes");
    }

    private static bool MissingKey(ForEachStatementSyntax loop)
    {
        var calls = loop.Statement.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => call.Ancestors().OfType<ForEachStatementSyntax>().FirstOrDefault() == loop)
            .Select(call => (call.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.ValueText)
            .ToArray();
        return calls.Contains("OpenComponent") && !calls.Contains("SetKey");
    }

    private static bool HasLiteralLabel(InvocationExpressionSyntax call)
    {
        if (call.Expression is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "AddAttribute" })
            return false;
        var args = call.ArgumentList.Arguments;
        return args.Count == 3 && args[1].Expression is LiteralExpressionSyntax name &&
            name.Token.ValueText is "aria-label" or "placeholder" or "title" &&
            args[2].Expression is LiteralExpressionSyntax value && value.Token.ValueText.Any(char.IsLetter);
    }

    private static bool HasAttribute(PropertyDeclarationSyntax property, string name) =>
        property.AttributeLists.SelectMany(list => list.Attributes)
            .Any(attribute => attribute.Name.ToString().Split('.').Last() is var value &&
                (value == name || value == name + "Attribute"));
}
