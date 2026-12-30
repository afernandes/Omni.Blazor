using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal static class OptionHighlight
{
    internal static RenderFragment Render<T>(string label, string term, CompareInfo culture, OptionSearch<T> options) => builder =>
    {
        if (term.Length == 0 || !options.MatchesText(label, term, culture))
        {
            builder.AddContent(0, label);
            return;
        }
        var offset = 0;
        while (offset < label.Length)
        {
            int length;
            var tail = label.AsSpan(offset);
            var index = options.Mode == OptionMatchMode.EndsWith
                ? culture.LastIndexOf(tail, term, options.Flags, out length)
                : culture.IndexOf(tail, term, options.Flags, out length);
            if (index < 0 || length == 0) break;
            builder.AddContent(1, label.Substring(offset, index));
            builder.OpenElement(2, "mark");
            builder.AddAttribute(3, "class", "omni-option-match");
            builder.AddContent(4, label.Substring(offset + index, length));
            builder.CloseElement();
            offset += index + length;
            if (options.Mode != OptionMatchMode.Contains) break;
        }
        builder.AddContent(5, label[offset..]);
    };
}
