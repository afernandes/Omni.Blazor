namespace Omni.Blazor.Reporting;

/// <summary>Authorized report session. Page numbers start at one. The caller owns the source, the viewer owns downloaded streams.</summary>
public interface IReportSource
{
    int PageCount { get; }
    string Title { get; }
    IReadOnlyList<string> Formats { get; }
    ValueTask<IReadOnlyList<string>> PageAsync(int number, CancellationToken token);
    ValueTask<Stream> ExportAsync(string format, CancellationToken token);
}
