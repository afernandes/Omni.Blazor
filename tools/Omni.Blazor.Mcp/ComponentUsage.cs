namespace Omni.Blazor.Mcp;

/// <summary>Validates declared parameter names and literal values without evaluating Razor.</summary>
internal static class ComponentUsage
{
    public static string Validate(ComponentCatalog catalog, string name, Dictionary<string, string> arguments)
    {
        if (catalog.Get(name) is not { } component)
            return $"Unknown component: {name}. Use search_components.";

        var errors = new List<string>();
        var supplied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in arguments)
        {
            if (!supplied.Add(key))
                errors.Add($"Duplicate parameter: {key}.");
            if (component.HasChildContent && key.Equals("ChildContent", StringComparison.OrdinalIgnoreCase))
                continue;
            var parameter = component.Parameters.FirstOrDefault(p => p.Name.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (parameter is null)
            {
                errors.Add($"Unknown parameter: {key}.");
                continue;
            }
            if (value is null)
            {
                errors.Add($"Missing value for {key}.");
                continue;
            }
            if (value.StartsWith('@')) continue;
            if (parameter.EnumValues is { Count: > 0 } choices &&
                !choices.Any(choice => choice.Name == value || $"{parameter.Type.TrimEnd('?')}.{choice.Name}" == value))
                errors.Add($"{key} expects {string.Join(", ", choices.Select(choice => choice.Name))}.");
            if (parameter.Type == "bool" && !bool.TryParse(value, out _))
                errors.Add($"{key} expects true or false.");
        }
        foreach (var parameter in component.Parameters.Where(p => p.Required && !supplied.Contains(p.Name)))
            errors.Add($"Required parameter: {parameter.Name}.");

        return errors.Count == 0
            ? $"{component.Name}: declared names and checked literals match. Compile Razor to verify expressions, types and bindings."
            : string.Join("\n", errors);
    }
}
