namespace Forneria.Demo.Pages.Pages.Showcase.Navigation;

public partial class StepperPage
{
    private int step1, step2;
    private string? email, senha, estab;
    private string plano = "pro";
    private string? _reference;
    private bool _invalid;

    private async Task<bool> ValidateAsync(int from, int to, CancellationToken token)
    {
        if (to <= from) return true;
        // Simulate a cancellable round trip before accepting the reference.
        await Task.Delay(300, token);
        _invalid = (_reference?.Trim().Length ?? 0) < 3;
        await InvokeAsync(StateHasChanged);
        return !_invalid;
    }
    private bool _skipped;
}
