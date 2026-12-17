using Forneria.Demo.Pages.Pages.Showcase.Forms;

namespace Omni.Blazor.Tests.Components.Inputs;

public sealed class UploadFileContentTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task CopyToAsync_InconsistentLength_FailsAndDisposesSource(int declared)
    {
        using var source = new MemoryStream([1, 2]);
        using var destination = new MemoryStream();
        using var content = new UploadFileContent(new UploadBrowserFile("file", declared, source),
            0, declared, _ => Task.CompletedTask, Xunit.TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            content.CopyToAsync(destination, Xunit.TestContext.Current.CancellationToken));
        Assert.False(source.CanRead);
        Assert.True(destination.CanWrite);
        Assert.True(destination.Length <= declared);
    }

    [Fact]
    public async Task CopyToAsync_CancelDuringTransfer_StopsAndDisposesSource()
    {
        using var lifetime = new CancellationTokenSource();
        using var source = new MemoryStream(new byte[65536]);
        using var destination = new MemoryStream();
        using var content = new UploadFileContent(new UploadBrowserFile("file", source.Length, source),
            0, source.Length, _ => lifetime.CancelAsync(), lifetime.Token);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            content.CopyToAsync(destination, Xunit.TestContext.Current.CancellationToken));
        Assert.False(source.CanRead);
        Assert.True(destination.CanWrite);
        Assert.InRange(destination.Length, 1, 65535);
    }
}
