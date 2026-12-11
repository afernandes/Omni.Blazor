using Omni.Blazor.Models;

namespace Omni.Blazor.Utilities;

internal static class CsvSafety
{
    public static string Prepare(string value, CsvTextPolicy policy, bool numeric = false)
    {
        if (!Enum.IsDefined(policy)) throw new ArgumentOutOfRangeException(nameof(policy));
        if (policy == CsvTextPolicy.PreserveText || numeric || value.Length == 0) return value;
        ReadOnlySpan<char> probe = value.AsSpan().TrimStart();
        return value[0] is '\t' or '\r' or '\n' || (!probe.IsEmpty && probe[0] is '=' or '+' or '-' or '@' or '＝' or '＋' or '－' or '＠')
            ? "'" + value : value;
    }
}
