namespace Omni.Blazor.Components;

public partial class OmniTooltipHost
{
    private string Position => FormattableString.Invariant(
        $"--omni-tip-x:{Tooltip.X}px; --omni-tip-y:{Tooltip.Y + 10}px;");
}
