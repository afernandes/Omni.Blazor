namespace Omni.Blazor.Components;

public partial class OmniStepper
{
    private int PreviousStep => FindEnabledStep(-1);
    private int NextStep => FindEnabledStep(1);

    private int FindEnabledStep(int direction)
    {
        for (var index = ActiveStep + direction; index >= 0 && index < _steps.Count; index += direction)
        {
            if (!_steps[index].Disabled) return index;
        }
        return -1;
    }
}
