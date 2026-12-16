using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

internal static class RenderedContrast
{
    // Composite the solid backgrounds of these demos in paint order, including the translucent hover color.
    internal static Task<double> MeasureAsync(ILocator button) => button.EvaluateAsync<double>("""
        element => {
            const context = document.createElement('canvas').getContext('2d', { willReadFrequently: true });
            function paint(color) {
                context.fillStyle = color;
                context.fillRect(0, 0, 1, 1);
                const [r, g, b] = context.getImageData(0, 0, 1, 1).data;
                const linear = channel => {
                    const value = channel / 255;
                    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
                };
                return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
            }
            const layers = [];
            for (let node = element; node; node = node.parentElement)
                layers.unshift(getComputedStyle(node).backgroundColor);
            let background = paint('white');
            for (const layer of layers) background = paint(layer);
            const text = paint(getComputedStyle(element).color);
            return (Math.max(text, background) + 0.05) / (Math.min(text, background) + 0.05);
        }
        """);
}
