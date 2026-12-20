namespace Forneria.Demo.Pages.ManagedLoad;

public sealed class LoadField(int number)
{
    public int Number { get; } = number;
    public string Value { get; set; } = string.Empty;
}
