# Seleção e pesquisa — SL07 a SL12

Comparação com `9b7d6c2` (SL01 a SL06). O ajuste independente do Escape no calendário pertence ao PR #200. O Playground permanece pausado.

## Resultados por lote

| Lote | Antes | Depois |
| --- | --- | --- |
| SL07 | 1.000 opções no AutoComplete para 1.000 resultados | O teste exige de 1 a 38 opções. No Chromium Server a 360 × 800 foram observadas 17. End revelou 1000 e a nova pesquisa encontrou 0009. |
| SL08 | 1.000 opções no MultiSelect | Entre 1 e 38 no teste de componentes. A seleção por End e Enter alcança o item 1.000. A lista múltipla compartilha a janela virtualizada. |
| SL09 | A igualdade padrão entre objetos era a única disponível. | Cinco componentes aceitam `ValueComparer`. O teste com duas instâncias de Uri do mesmo host mantém a instância vinculada, com zero republicações. |
| SL10 | Ao trocar de página, o chip de “1:Ana” exibia só “1”. | O chip preserva “1:Ana”. O Select também preserva a descrição ao reabrir e a descarta na troca de fonte ou versão. |
| SL11 | Quase 10 milhões de chamadas ao projetar 100 valores no fim de uma lista de 100 mil. | Uma passagem, com até uma projeção por registro. As posições preservam a ordem dos chips. |
| SL12 | A primeira execução bloqueou o envio vazio, mas não exibiu as duas mensagens. | O novo exemplo em /showcase/select liga os campos ao contexto de validação. A regressão exige ambas as mensagens, digitação de 9 por toque, seleção de 0009 e destino 1000, confirmação e nova validação após remoção. |

## Critérios de uso

- A janela entra em ação acima de 200 opções. O AutoComplete a usa com fonte local e sem `ItemTemplate`. A lista múltipla a usa sem `DescriptionSelector`, inclusive para opções já carregadas pelo MultiSelect. Templates e descrições podem ter alturas variáveis e continuam com a renderização integral.
- Linhas de 36 px, com até 32 itens mais a margem do virtualizador. O navegador remove a referência ARIA quando o item ativo sai da janela. Virtualizar não elimina a materialização da fonte, a filtragem local ou a renderização de chips. Para limitar transferências e retenção de páginas, use `ItemsProvider` e `MaxProviderItems`.
- Em OmniSelect, OmniAutoComplete, OmniListBox, OmniMultiListBox e OmniMultiSelect, `ValueComparer` recebe um `IEqualityComparer<T>` do tipo vinculado. Quando há `ValueSelector`, a comparação usa a projeção. Implemente igualdade e hash pelo mesmo identificador estável. O padrão continua sendo a igualdade do tipo.
- O cache remoto preserva somente opções selecionadas que chegaram a ser carregadas. Um valor externo ainda desconhecido continua usando o texto do próprio valor até encontrar sua opção.

## Medição de volume

A fonte é um vetor de inteiros. Os últimos 100 são selecionados no MultiSelect fechado. O teste mede a criação do componente e a resolução dos rótulos, sem incluir a construção do vetor nem a consulta posterior ao DOM. A contagem de chamadas é o critério de regressão. Tempos e bytes são diagnósticos e não limites de CI. `GC.GetTotalAllocatedBytes(true)` inclui alocações do processo, não representa heap retido.

A primeira série, sem aquecimento, misturou inicialização do bUnit com o caso de 10 mil. A mediana passou de 655,10 para 831,36 ms nesse caso e de 63,19 para 14,11 ms no segundo caso, de 100 mil. Para controlar a inicialização, repetimos as duas versões com uma renderização pequena antes do cronômetro.

### Série com aquecimento

Medianas de três processos por versão, alternando a base e a versão atual. A mesma classe SelectionVolumeTests foi compilada nas duas árvores em Release. Na base a asserção de uma única passagem falha como esperado. A máquina também executava testes de navegador. O executor inverteu a ordem dos volumes entre as versões. Os bytes e tempos têm essa limitação, em especial o primeiro caso de cada processo.

| Itens | Projeções antes → depois | Mediana antes → depois | Bytes alocados antes → depois |
| ---: | ---: | ---: | ---: |
| 10.000 | 995.050 → 10.000 | 36,80 → 25,61 ms | 1.030.640 → 1.588.688 |
| 100.000 | 9.995.050 → 100.000 | 83,24 → 12,12 ms | 1.589.880 → 1.028.272 |

As chamadas diminuíram cerca de 99% nos dois tamanhos. Os intervalos de tempo com 10 mil se sobrepõem. Não há evidência de redução geral nas alocações. As medições de 100 mil não simulam a criação de 100 mil chips.

```powershell
dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~ManySelectedValuesSL11" --logger "console;verbosity=detailed"
```

## Validação

- 3.448 testes de componentes e unidade passaram na suíte completa em Release, com dez novos casos dos seletores e um de Escape no DatePicker.
- O teste de integração em 360 × 800 usa toque emulado e o teclado virtual real da biblioteca. A primeira ordem do Showcase desviava um teste de recorte da lista curta para o novo exemplo virtualizado. O exemplo do terminal ficou depois das demonstrações existentes. Mantivemos as asserções da lista curta e um cenário separado para o item 1.000.
- A cobertura de navegadores não substitui validação em aparelho físico nem homologação com tecnologia assistiva.
- Depois de recompilar os dois hosts, os sete testes afetados passaram nas cinco combinações. A repetição completa dos 27 cenários passou em Chromium, Firefox e WebKit no Server e em Chromium e Firefox no WebAssembly (135/135). Foram incluídos os testes existentes do botão do calendário e do formulário de entradas avançadas, sem alteração do Playground.
- A formatação da solução para os arquivos C# alterados retornou código zero com aviso de carregamento do workspace. As verificações de segurança assíncrona, literais e tokens passaram.

```powershell
$env:OMNI_BROWSER_CONFIGURATION = 'Release'
$env:OMNI_BROWSER_HOST = 'server'
$env:OMNI_BROWSER_ENGINE = 'chromium'
dotnet test test/Omni.Blazor.BrowserTests -c Release --filter "FullyQualifiedName~SelectBrowserTests|FullyQualifiedName~ChoiceKeyboardBrowserTests|FullyQualifiedName~OptionPanelBrowserTests|FullyQualifiedName~PopupAccessibilityBrowserTests.Toggle_Popup|FullyQualifiedName~Edit_AdvancedInputs_PropagatesEventsAndProperties"
```
