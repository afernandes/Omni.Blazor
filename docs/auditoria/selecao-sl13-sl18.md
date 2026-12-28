# Seleção e pesquisa — SL13 a SL18

Base de comparação `ca4eb26` (SL12). A demonstração fica em `/showcase/select`. O Playground permanece pausado.

| Lote | Antes | Resultado verificado |
| --- | --- | --- |
| SL13 | A página seguinte dependia de uma ação explícita. O AutoComplete remoto montava 1.000 opções. | Com `LoadMoreOnScroll` a rolagem carrega a página seguinte. A janela do bUnit ficou em 38 opções. A primeira tentativa em Chromium voltava ao início ao anexar a página. A atualização da coleção preserva a posição. No cenário final, AutoComplete e MultiSelect carregam seis páginas de 50 itens e End alcança 300. |
| SL14 | Uma chave externa sem opção carregada ficava sem descrição. | Para 1, 3, 2, 3 com 1 já disponível, uma chamada a `ResolveItems` pediu 3 e 2. Os três rótulos aparecem na ordem de seleção. A chave extra foi ignorada. Há testes de troca, erro e descarte. |
| SL15 | O Select usava um único tipo para item e valor. | `OmniLookup<TItem,TValue>` resolve o texto da chave 3 sem abrir páginas. A primeira página permite trocar para 5. Para distinguir ausência de zero, use uma chave anulável. |
| SL16 | A lista de opções era plana. | `GroupSelector` identifica sequências contíguas. A filtragem remove o grupo vazio, os cabeçalhos ficam fora da navegação e a escolha de Salvador publica BA. |
| SL17 | Três valores exibiam três chips e era possível incluir um quarto. | Com limite de duas escolhas e um chip visível, os três valores externos permanecem, o contador mostra +2 e a quarta inclusão fica bloqueada. Remover um valor atualiza para +1. |
| SL18 | Faltava uma regressão combinando janela remota, sobreposição e reaberturas. | Nas 100 consultas pendentes, todos os tokens anteriores foram cancelados e nenhuma resposta tardia substituiu o resultado final. Em 500 ciclos houve 500 consultas, até 38 opções por abertura e zero opções montadas após cada Escape. |

## Continuidade da rolagem

O cenário original com páginas de 250 itens cobria apenas a lista já virtualizada. Em Chromium Server a 360 × 800, com páginas de 50 itens, a altura útil do painel mudou de 782 para 440 px durante a rolagem e impediu a próxima consulta. Com o limite aplicado desde a primeira página, a altura útil permaneceu em 278 px. Na troca de 200 para 250 opções, a altura acumulada das linhas também deslocava o item 200 para fora da tela. As fontes elegíveis agora usam a mesma altura de linha de 36 px desde a primeira página. A regressão verifica que o último item anterior continua visível em cada transição.

## Limites de uso

- A rolagem é opcional em Select, MultiSelect e AutoComplete. O botão continua disponível. A paginação é sequencial e respeita `MaxProviderItems`. Não há acesso aleatório ao conjunto remoto inteiro.
- A janela de linhas fixas exige mais de 200 opções. Agrupamento, descrições de altura variável ou templates personalizados podem exigir renderização completa. Ordene a fonte por grupo para manter cabeçalhos únicos entre páginas.
- O resolvedor aceita cancelamento. Altere `ProviderVersion` para invalidar a mesma fonte após uma atualização externa. `ResolveFailed` permite tratar erros. O valor vinculado permanece intacto.
- `MaxSelectedItems` limita novas inclusões. `MaxVisibleChips` e `CompactChips` controlam a apresentação. Os padrões preservam a seleção sem limite e a apresentação anterior.

## Medição

Execução Release em bUnit com um aquecimento e 30 pesquisas, sem debounce. O provedor em memória informa 100 mil resultados e entrega uma página de mil itens, com retenção limitada a mil. Para reproduzir, execute o teste abaixo em processo separado. Na base SL12, use o mesmo teste sem o parâmetro novo e compare a saída anterior à asserção da janela.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~Search_RepeatedRemoteQueriesSL18" --logger "console;verbosity=detailed"
```

| Indicador | SL12 | SL18 |
| --- | ---: | ---: |
| Chamadas com aquecimento | 31 | 31 |
| Opções montadas no início e no fim | 1.000 | 38 |
| Bytes alocados no processo durante 30 pesquisas | 170.662.864 | 29.236.544 |
| Tempo observado em ms | 983,41 | 239,89 |

A redução das alocações foi de 82,9% nesta amostra. Antes do ajuste das páginas de 50 itens, a mesma prova em SL18 registrou 29.229.584 bytes e 140,03 ms. `GC.GetTotalAllocatedBytes` inclui o executor e o bUnit. O tempo varia com a carga da máquina. Os testes verificam limites de renderização e respostas obsoletas. Não medem memória retida após coleta, latência de rede ou uso contínuo em produção.

## Compatibilidade e regressões

- ApiCompat do SDK 10.0.405 comparou as DLLs Release de SL12 e SL18 sem quebra detectada. Para compilar o arquivo Git de SL12 fora do repositório, foi usada a versão MinVer 0.13.1-alpha.0.53. A primeira tentativa sem MinVer gerou a versão padrão 1.0.0.0 e o diagnóstico CP0003. A execução final usou 0.0.0.0 nos dois assemblies, sem supressões.
- O catálogo passou de 220 para 221 componentes. Os 3.151 parâmetros anteriores conservaram nome, tipo, categoria, obrigatoriedade e padrão. Foram adicionadas 46 entradas, incluindo as do novo Lookup.
- A suíte Release passou nos 3.468 testes. Os testes de volume cobrem 500 ciclos e consultas concorrentes em processos de teste locais.
- Na primeira rodada, 28 cenários passaram em cada uma das cinco combinações. Após ampliar o caso para seis páginas e corrigir a transição, os 15 cenários de SelectBrowserTests e OptionPanelBrowserTests passaram novamente em Server com Chromium, Firefox e WebKit e em WebAssembly com Chromium e Firefox. O cenário de rolagem usa viewport de 360 × 800. Não houve homologação com leitor de tela físico.
