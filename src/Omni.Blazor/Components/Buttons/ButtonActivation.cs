using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

/// <summary>Fallback when the first click precedes the overlay module's capture listener.</summary>
internal static class ButtonActivation
{
    // This is a synchronous call stack, isolated per thread. Never await inside
    // the scope or flow an opener into continuations that may run much later.
    [ThreadStatic]
    private static ElementReference? _current;

    internal static ElementReference? Current => _current;

    internal static Task Invoke(ElementReference button, EventCallback<MouseEventArgs> callback, MouseEventArgs args)
    {
        var previous = _current;
        try
        {
            _current = button;
            return callback.InvokeAsync(args);
        }
        finally
        {
            _current = previous;
        }
    }
}
