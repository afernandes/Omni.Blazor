using System.Globalization;

namespace Omni.Blazor.Components;

public partial class OmniVirtualKeyboard
{
    private static string RemoveLastGrapheme(string value)
    {
        var elements = StringInfo.GetTextElementEnumerator(value);
        var start = 0;
        while (elements.MoveNext()) start = elements.ElementIndex;
        return value[..start];
    }
}
