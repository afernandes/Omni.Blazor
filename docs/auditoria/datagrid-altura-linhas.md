# DataGrid — altura durante o carregamento

Auditoria de 16/12/2026 em Windows, Release. Referência anterior à correção no commit `7fb589d` do PR #147. Playground pausado.

## O que variava

No exemplo de seis pedidos em `/showcase/datagrid`, o texto monoespaçado e o badge de status ampliavam a caixa de linha das células. As barras de carregamento tinham menos conteúdo e o navegador encolhia as linhas. Ao ocultar apenas o badge no Firefox compacto, a primeira linha passou de 35,40 para 34,35 px. Ocultar também os valores monoespaçados fez a linha atingir os mesmos 33,85 px do skeleton. O resultado se repetiu nos outros motores com pequenas diferenças de arredondamento.

Havia uma segunda fonte de variação. Em uma rodada separada no WebKit, a primeira leitura após selecionar compact ainda encontrou 12 px de espaçamento vertical. O skeleton já usava os 7 px solicitados. Medir a linha com dados em comfortable e o skeleton em spacious com as dimensões medidas no Firefox antes da correção produz uma diferença de 6,45 px (51,85 − 45,40). Esse valor coincide com o do CI do PR #146. A execução original não registrou o espaçamento efetivo, portanto a causa exata daquele resultado no Linux permanece incerta.

## Medição em Server a 1280 × 800

Altura da primeira linha em pixels CSS, com dados, durante o carregamento e após a restauração. A última coluna mede o deslocamento absoluto do corpo inteiro da tabela ao entrar no estado de carregamento.

| Motor | Densidade | Antes | Depois | Variação do corpo antes → depois |
| --- | --- | --- | --- | --- |
| Firefox | Compacta | 35,40 → 33,85 → 35,40 | 36,85 → 36,85 → 36,85 | 9,30 → < 0,01 |
| Firefox | Confortável | 45,40 → 43,85 → 45,40 | 46,85 → 46,85 → 46,85 | 9,30 → < 0,01 |
| Firefox | Espaçosa | 53,40 → 51,85 → 53,40 | 54,85 → 54,85 → 54,85 | 9,30 → < 0,01 |
| Chromium | Compacta | 35,94 → 33,84 → 35,94 | 36,84 → 36,84 → 36,84 | 12,56 → < 0,01 |
| Chromium | Confortável | 45,94 → 43,84 → 45,94 | 46,84 → 46,84 → 46,84 | 12,56 → < 0,01 |
| Chromium | Espaçosa | 53,94 → 51,84 → 53,94 | 54,84 → 54,84 → 54,84 | 12,56 → < 0,01 |
| WebKit | Compacta | 35,39 → 33,84 → 35,39 | 36,84 → 36,84 → 36,84 | 9,28 → < 0,01 |
| WebKit | Confortável | 45,39 → 43,84 → 45,39 | 46,84 → 46,84 → 46,84 | 9,28 → < 0,01 |
| WebKit | Espaçosa | 53,39 → 51,84 → 53,39 | 54,84 → 54,84 → 54,84 | 9,28 → < 0,01 |

## Correção e limites

A grade reserva uma linha de texto (`1lh`), 4 px para o espaçamento interno do badge e o espaçamento vertical das células nas duas extremidades. Em uma linha de tabela a propriedade `height` funciona como mínimo. No exemplo, essa escolha acrescenta cerca de 0,91 a 1,45 px por linha preenchida. A reserva se aplica às linhas de dados planas e hierárquicas e às barras quando o skeleton padrão está ativo. A virtualização vertical continua usando seu próprio dimensionamento. Grades sem skeleton e templates de carregamento próprios mantêm o comportamento anterior.

As medições comparam quantidades iguais de registros e placeholders, com uma linha de texto por célula. Templates maiores e textos com várias linhas continuam podendo aumentar a altura. Páginas com quantidades diferentes de dados e placeholders também podem mudar de tamanho.

## Regressões

- `GridHeaderBrowserTests.Loading_AllDensities_KeepsNumericAlignmentAndRestoresData` aguarda fontes e confere o espaçamento calculado de 7, 12 e 16 px. Compara as seis linhas e o corpo da tabela nas duas transições, com tolerância de 0,5 px. A verificação anterior aceitava 3 px na primeira linha ao entrar no carregamento. O teste preserva as verificações de alinhamento e estado ocupado e confirma que uma segunda linha de texto expande a célula.
- O teste ampliado falhou nos três motores antes da correção, com a primeira diferença no corpo da tabela compacta.
- `OmniDataGridLoadingTests` cobre ativação e desativação da reserva, hierarquia, virtualização vertical e prioridade do template personalizado.

## Validação local

- Builds Release do Server e do WebAssembly sem avisos ou erros. Passaram os 2.913 testes da biblioteca, 66 do gerador de catálogo e 39 dos scripts. Os controles de segurança assíncrona, localização e tokens passaram. A verificação de formatação dos arquivos C# alterados retornou zero com aviso de carregamento do workspace.
- `GridHeaderBrowserTests` passou em 6/6 casos em cada combinação de Server e WebAssembly com Firefox 162, Chromium 160 e WebKit 27.2. O teste das três densidades está incluído em cada combinação.
- No Server, a repetição do caso de carregamento com os filtros `GridWindowBrowserTests.Scroll_` e `GridViewportDeliveryTests` passou em 7/7 casos por navegador. Há sobreposição entre essas execuções.
- Ensaio adicional em Server com seis ciclos por motor, alternando temas escuro e claro e percorrendo as três densidades. Nas 54 trocas, a leitura imediata encontrou o espaçamento anterior em cinco casos (dois no Chromium e três no WebKit). Em duas trocas para spacious no WebKit, ainda havia 12 px em vez de 16 px. Depois de confirmar o espaçamento efetivo, a maior diferença medida entre dados, skeleton e retorno foi inferior a 0,01 px. As leituras no Firefox local não reproduziram a troca atrasada.

Para repetir a regressão, compile o host e os testes em Release. Defina `OMNI_BROWSER_ENGINE` como `firefox`, `chromium` ou `webkit` e `OMNI_BROWSER_HOST` como `server` ou `wasm`. Execute `dotnet test test/Omni.Blazor.BrowserTests -c Release --no-build --filter "FullyQualifiedName~GridHeaderBrowserTests"`.
