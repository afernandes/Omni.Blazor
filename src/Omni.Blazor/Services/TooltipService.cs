using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Services;

public class TooltipService
{
    public RenderFragment? Content { get; private set; }
    public string? Text { get; private set; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public bool IsOpen { get; private set; }
    public event Action? OnChange;

    private object? _owner;

    public void Open(double x, double y, string text) => OpenFor(null, x, y, text);

    internal void OpenFor(object? owner, double x, double y, string text)
    {
        _owner = owner;
        X = x; Y = y; Text = text; Content = null; IsOpen = true;
        OnChange?.Invoke();
    }

    public void Open(double x, double y, RenderFragment content)
    {
        _owner = null;
        X = x; Y = y; Content = content; Text = null; IsOpen = true;
        OnChange?.Invoke();
    }

    internal void CloseFor(object owner)
    {
        if (ReferenceEquals(owner, _owner)) Close();
    }

    public void Close()
    {
        if (!IsOpen) return;
        _owner = null;
        IsOpen = false; Content = null; Text = null;
        OnChange?.Invoke();
    }
}
