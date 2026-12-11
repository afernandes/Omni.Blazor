namespace Omni.Localization;

/// <summary>CLDR decimal operands. Decimal scale preserves visible trailing zeroes.</summary>
internal readonly struct PluralOperands
{
    public PluralOperands(decimal value)
    {
        N = Math.Abs(value);
        I = decimal.Truncate(N);
        V = (decimal.GetBits(value)[3] >> 16) & 0xff;
        decimal scale = 1;
        for (int digit = 0; digit < V; digit++) scale *= 10;
        F = (N - I) * scale;
        T = F;
        W = V;
        while (W > 0 && T % 10 == 0) { T /= 10; W--; }
    }

    public decimal N { get; }
    public decimal I { get; }
    public int V { get; }
    public int W { get; }
    public decimal F { get; }
    public decimal T { get; }
    // The decimal API receives expanded values, not compact notation (1c6).
    public int C => 0;
    public int E => 0;
}
