using Microsoft.Extensions.DependencyInjection;
using Omni.Blazor.Services;

namespace Omni.Blazor.Tests.Services;

public sealed class CommandHistoryConcurrencyTests : TestContextBase
{
    [Fact]
    public async Task ClearAsync_RegistroAguardandoLeitura_CancelaRegistroAnteriorALimpeza()
    {
        var read = JSInterop.Setup<string?>("omniBlazor.storageGet", "omni-cmdk-mru:pending-record");
        var service = Services.GetRequiredService<CommandHistoryService>();
        var pending = service.RecordAsync("pending-record", "anterior");
        await service.ClearAsync("pending-record");
        read.SetResult("{}");
        await pending;
        Assert.Empty(await service.LoadAsync("pending-record"));
    }

    [Fact]
    public async Task RecordAsync_SnapshotAnterior_PermaneceImutavel()
    {
        var service = Services.GetRequiredService<CommandHistoryService>();
        var snapshot = await service.LoadAsync("snapshot");
        await service.RecordAsync("snapshot", "novo");
        Assert.Empty(snapshot);
        Assert.True((await service.LoadAsync("snapshot")).ContainsKey("novo"));
    }

    [Fact]
    public async Task ClearAsync_LeituraPendente_NaoRestauraDadosApagados()
    {
        var read = JSInterop.Setup<string?>("omniBlazor.storageGet", "omni-cmdk-mru:race");
        var service = Services.GetRequiredService<CommandHistoryService>();
        var pending = service.LoadAsync("race");
        await service.ClearAsync("race");
        read.SetResult("{\"antigo\":1}");
        Assert.Empty(await pending);
        Assert.Empty(await service.LoadAsync("race"));
    }

    [Fact]
    public async Task RecordAsync_MaisDeCemComandos_RetemApenasRecentes()
    {
        var service = Services.GetRequiredService<CommandHistoryService>();
        for (int i = 0; i < 110; i++) await service.RecordAsync("bound", i.ToString());
        var snapshot = await service.LoadAsync("bound");
        Assert.Equal(100, snapshot.Count);
        Assert.False(snapshot.ContainsKey("0"));
        Assert.True(snapshot.ContainsKey("109"));
    }
}
