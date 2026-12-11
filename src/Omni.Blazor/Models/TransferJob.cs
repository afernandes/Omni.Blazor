namespace Omni.Blazor.Models;

/// <summary>Replayable transfer operation. Each attempt must open and dispose its own streams; retry restarts the operation.</summary>
public sealed record TransferJob(string Id, string Name, Func<IProgress<TransferProgress>, CancellationToken, Task> Execute);
