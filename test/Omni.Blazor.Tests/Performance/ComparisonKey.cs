namespace Omni.Blazor.Tests.Performance;

internal sealed class ComparisonKey(int value, Action compared) : IComparable
{
    private int Value { get; } = value;

    public int CompareTo(object? obj)
    {
        compared();
        return Value.CompareTo(((ComparisonKey)obj!).Value);
    }
}
