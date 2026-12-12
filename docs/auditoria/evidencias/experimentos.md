# Sondas isoladas

## A01

Inserir na cópia de teste em test/Omni.Blazor.Tests/AuditBindingTests.cs e executar o filtro FullyQualifiedName~AuditBindingTests.

~~~csharp
using Bunit;
using Omni.Blazor.Components;

namespace Omni.Blazor.Tests.Components.Inputs;

public class AuditBindingTests : TestContextBase
{
    [Fact]
    public void Render_ExpressionRemoved_ClearsResolvedName()
    {
        var model = new { Brand = "#ff0000" };
        var cut = Render<OmniColorPicker>(p => p
            .Add(c => c.Value, model.Brand)
            .Add(c => c.ValueExpression, () => model.Brand));
        Assert.Equal("Brand", cut.Instance.ResolvedName);
        cut.Render(p => p.Add(c => c.ValueExpression, (System.Linq.Expressions.Expression<Func<string?>>?)null));
        Assert.Null(cut.Instance.ValueExpression);
        Assert.Equal(string.Empty, cut.Instance.ResolvedName);
    }
}

~~~

Resultado efetivo

~~~text
 Strings differ
Expected: ""
Actual:   "Brand"
           ↑ (pos 0)

~~~

## A11

Node 26.13.0, arquivo storage.mjs na raiz da cópia, execução com node storage.mjs.

~~~js
import {invoke} from './src/Omni.Blazor/wwwroot/js/modules/omni-core.js';
globalThis.window={localStorage:{setItem(){throw Error('quota')},removeItem(){throw Error('blocked')}}};
for(const k of ['storageSet','storageRemove'])console.log(k,await invoke(k,['audit','{}']));

~~~

Saída observada

~~~text
storageSet undefined
storageRemove undefined
~~~

## Teclado e semântica

Cada vetor de aba contém texto, foco, tabIndex, aria-selected e existência do destino de aria-controls. Nos demais papéis, role, aria-label, aria-valuenow e quantidade de botões internos. Primeira linha com versões do Chromium e do axe.

~~~text
159.0.8154.6 4.14.1
tabs Omni.Blazor — Component showcase 1
Start [
  [ 'Detalhes', true, 0, 'true', true ],
  [ 'Histórico', false, 0, 'false', false ],
  [ 'Permissões', false, 0, 'false', false ],
  [ 'Integrações', false, 0, 'false', false ]
]
ArrowRight [
  [ 'Detalhes', true, 0, 'true', true ],
  [ 'Histórico', false, 0, 'false', false ],
  [ 'Permissões', false, 0, 'false', false ],
  [ 'Integrações', false, 0, 'false', false ]
]
End [
  [ 'Detalhes', true, 0, 'true', true ],
  [ 'Histórico', false, 0, 'false', false ],
  [ 'Permissões', false, 0, 'false', false ],
  [ 'Integrações', false, 0, 'false', false ]
]
Tab [
  [ 'Detalhes', false, 0, 'true', true ],
  [ 'Histórico', true, 0, 'false', false ],
  [ 'Permissões', false, 0, 'false', false ],
  [ 'Integrações', false, 0, 'false', false ]
]
Enter [
  [ 'Detalhes', false, 0, 'false', false ],
  [ 'Histórico', true, 0, 'true', true ],
  [ 'Permissões', false, 0, 'false', false ],
  [ 'Integrações', false, 0, 'false', false ]
]
splitter Omni.Blazor — Component showcase 1
[
  [ 'separator', null, null, 0 ],
  [ 'separator', null, null, 0 ],
  [ 'separator', null, null, 0 ],
  [ 'separator', null, null, 0 ],
  [ 'separator', null, null, 1 ]
]
buttons Omni.Blazor — Component showcase 1
slider-rating Omni.Blazor — Component showcase 1
[
  [ 'img', 'Avaliação 4.5 de 5', '4.5', 0 ],
  [ 'img', 'Avaliação 3 de 5', '3', 0 ]
]
progress-circular Omni.Blazor — Component showcase 1
[
  [ 'progressbar', null, '65', 0 ],
  [ 'progressbar', null, '65', 0 ],
  [ 'progressbar', null, '72', 0 ],
  [ 'progressbar', null, '72', 0 ],
  [ 'progressbar', null, '72', 0 ]
]
/cadastros/categorias Omni.Blazor — Component showcase 1

~~~

## A12 · Ordem das gravações

Inserir em test/Omni.Blazor.Tests/AuditOrderTests.cs e usar filtro FullyQualifiedName~AuditOrderTests. O primeiro teste de igualdade do estado da tela passou. A última asserção sobre o JSON falhou. A sonda intercepta o argumento encaminhado à fronteira JS no bUnit.

~~~csharp
using Bunit;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Tests.Components.Data;

public class AuditOrderTests : TestContextBase
{
    [Fact]
    public async Task ApplyViewStateAsync_EarlierCallbackFinishesLast_PersistsLatestIntent()
    {
        var blocked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Render<OmniDataGrid<string>>(p => p
            .Add(c => c.Data, new[] { "one", "two" })
            .Add(c => c.PersistKey, "sample")
            .Add(c => c.Columns, b =>
            {
                b.OpenComponent<OmniDataGridColumn<string>>(0);
                b.AddAttribute(1, "Title", "Length");
                b.AddAttribute(2, "Property", (Func<string, object?>)(s => s.Length));
                b.CloseComponent();
            })
            .Add(c => c.ViewStateChanged, EventCallback.Factory.Create<DataGridViewState>(
                this, async state =>
                {
                    if (state.Search != "one") return;
                    entered.TrySetResult();
                    await blocked.Task;
                })));
        var initial = cut.Instance.CaptureViewState();
        var first = cut.InvokeAsync(() => cut.Instance.ApplyViewStateAsync(initial with { Search = "one" }));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => cut.Instance.ApplyViewStateAsync(initial with { Search = "two" }));
        blocked.TrySetResult();
        await first;
        Assert.Equal("two", cut.Instance.CaptureViewState().Search);
        var writes = JSInterop.Invocations.Where(i => i.Identifier == "omniBlazor.storageSet").ToArray();
        Assert.NotEmpty(writes);
        using var json = System.Text.Json.JsonDocument.Parse((string)writes.Last().Arguments[1]!);
        Assert.Equal("two", json.RootElement.GetProperty("search").GetString());
    }
}


~~~

~~~text
 Strings differ
           ↓ (pos 0)
Expected: "two"
Actual:   "one"
           ↑ (pos 0)

~~~
