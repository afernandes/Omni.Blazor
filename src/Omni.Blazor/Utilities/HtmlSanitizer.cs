using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Omni.Blazor.Utilities;

/// <summary>HTML5 parsing followed by a restrictive rich-text allowlist. No scripts or resource loader are enabled.</summary>
internal static partial class HtmlSanitizer
{
    private static readonly HashSet<string> AllowedTags = new(StringComparer.Ordinal)
    {
        "p", "div", "span", "br", "h1", "h2", "h3", "h4", "h5", "h6", "b", "strong", "i", "em",
        "s", "u", "del", "sub", "sup", "blockquote", "pre", "code", "ul", "ol", "li", "a", "img",
        "table", "thead", "tbody", "tfoot", "tr", "td", "th", "caption", "hr", "font"
    };
    private static readonly HashSet<string> DroppedTags = new(StringComparer.Ordinal)
    { "script", "style", "iframe", "object", "embed", "form", "svg", "math", "meta", "base", "link", "template", "noscript" };

    public static string Sanitize(string html)
    {
        if (string.IsNullOrEmpty(html)) return string.Empty;
        var parser = new HtmlParser(new HtmlParserOptions { IsScripting = true });
        using var document = parser.ParseDocument("");
        var body = document.Body!;
        foreach (var node in parser.ParseFragment(html, body).ToArray()) body.AppendChild(node);
        // Reverse traversal allows unwrapping safe unknown containers without
        // bypassing checks on their descendants or recursively using the stack.
        foreach (var element in body.QuerySelectorAll("*").Reverse().ToArray())
        {
            string tag = element.LocalName;
            if (element.NamespaceUri != "http://www.w3.org/1999/xhtml" || DroppedTags.Contains(tag))
            {
                element.Remove();
                continue;
            }
            if (!AllowedTags.Contains(tag))
            {
                foreach (var child in element.ChildNodes.ToArray()) element.Parent!.InsertBefore(child, element);
                element.Remove();
                continue;
            }
            foreach (var attribute in element.Attributes.ToArray())
            {
                string name = attribute.Name;
                string value = attribute.Value;
                element.RemoveAttribute(name);
                if (name is "title" or "alt") element.SetAttribute(name, value);
                else if ((tag == "a" && name == "href") || (tag == "img" && name == "src"))
                    element.SetAttribute(name, SafeUrl(value, tag == "img"));
                else if (name is "width" or "height" or "colspan" or "rowspan" or "start"
                    && int.TryParse(value, out int size) && size is > 0 and <= 10000)
                    element.SetAttribute(name, size.ToString(System.Globalization.CultureInfo.InvariantCulture));
                else if (name == "dir" && value is "ltr" or "rtl" or "auto") element.SetAttribute(name, value);
                else if (name == "class" && ClassRegex().IsMatch(value)) element.SetAttribute(name, value);
                else if (name == "style")
                {
                    string style = SafeStyle(value);
                    if (style.Length > 0) element.SetAttribute(name, style);
                }
                else if (tag == "a" && name == "target" && value == "_blank") element.SetAttribute(name, value);
            }
            if (element.GetAttribute("target") == "_blank") element.SetAttribute("rel", "noopener noreferrer");
        }
        // Comments carry no rich-text meaning and should not cross the trust boundary.
        var pending = new Stack<INode>(body.ChildNodes.Reverse());
        while (pending.TryPop(out var node))
        {
            if (node.NodeType == NodeType.Comment) node.Parent?.RemoveChild(node);
            else foreach (var child in node.ChildNodes.Reverse()) pending.Push(child);
        }
        return body.InnerHtml;
    }

    private static string SafeUrl(string value, bool image)
        => image && DataImageRegex().IsMatch(value.Trim()) ? value.Trim() : UrlSafety.Sanitize(value) ?? "#";

    private static string SafeStyle(string value)
    {
        var result = new List<string>();
        foreach (string declaration in value.Split(';'))
        {
            int separator = declaration.IndexOf(':');
            if (separator < 0) continue;
            string name = declaration[..separator].Trim().ToLowerInvariant();
            string content = declaration[(separator + 1)..].Trim().ToLowerInvariant();
            bool allowed = name switch
            {
                "text-align" => content is "left" or "right" or "center" or "justify" or "start" or "end",
                "font-weight" => content is "normal" or "bold" or "400" or "700",
                "font-style" => content is "normal" or "italic",
                "text-decoration" => content is "none" or "underline" or "line-through",
                "color" or "background-color" => ColorRegex().IsMatch(content),
                _ => false
            };
            if (allowed) result.Add(name + ":" + content);
        }
        return string.Join(';', result);
    }

    [GeneratedRegex(@"^data:image/(?:png|jpeg|jpg|gif|webp);base64,[a-z0-9+/]*={0,2}$", RegexOptions.IgnoreCase)]
    private static partial Regex DataImageRegex();
    [GeneratedRegex(@"^(?:omni-md-table|language-[a-zA-Z0-9_-]+)$")]
    private static partial Regex ClassRegex();
    [GeneratedRegex(@"^(?:[a-z]+|#[0-9a-f]{3,8}|(?:rgb|rgba|hsl|hsla)\([0-9.,% /+-]+\))$")]
    private static partial Regex ColorRegex();
}
