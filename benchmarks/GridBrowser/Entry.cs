namespace GridBrowser;

public sealed record Entry(int N)
{
    public string Category => N % 2 == 0 ? "Even" : "Odd";
}
