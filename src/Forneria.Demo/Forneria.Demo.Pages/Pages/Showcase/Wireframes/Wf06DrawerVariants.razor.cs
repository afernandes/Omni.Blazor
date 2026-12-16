using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Wireframes;

public partial class Wf06DrawerVariants
{
    private static readonly DrawerVariant[] _variants =
    {
        DrawerVariant.Persistent,
        DrawerVariant.Mini,
        DrawerVariant.Temporary,
        DrawerVariant.Responsive,
    };

    private DrawerVariant _current = DrawerVariant.Responsive;
    private bool _open = true;

    private void SelectVariant(DrawerVariant variant)
    {
        if (_current == variant) return;
        _current = variant;
        _open = variant is DrawerVariant.Persistent or DrawerVariant.Responsive;
    }
}
