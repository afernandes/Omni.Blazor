using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;

namespace Omni.Blazor.Interactions;

internal sealed class ValidationProbe(int delay)
{
    private readonly ConcurrentQueue<double> _invalid = new();
    private readonly ConcurrentQueue<double> _valid = new();

    public Func<string?, Task<string?>> Validator => ValidateAsync;

    private async Task<string?> ValidateAsync(string? value)
    {
        long started = Stopwatch.GetTimestamp();
        if (delay == 0) await Task.Yield();
        else await Task.Delay(delay);
        bool invalid = value == "bad";
        (invalid ? _invalid : _valid).Enqueue(Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        return invalid ? "Invalid" : null;
    }

    public void Report(int clients, bool reconnect)
    {
        int expected = clients * (reconnect ? 31 : 30);
        if (_invalid.Count != expected || _valid.Count != expected)
        {
            throw new InvalidOperationException($"Expected {expected} pairs. Invalid={_invalid.Count}, valid={_valid.Count}.");
        }

        Console.WriteLine(JsonSerializer.Serialize(new { delay, invalidMs = _invalid, validMs = _valid }));
    }
}
