# 127 · Seleção e pesquisa remota

A revisão cobre os componentes existentes de seleção simples, múltipla, busca por texto e escolha de entidades. O catálogo não contém um componente separado chamado OmniComboBox. A ampliação das prévias permanece pausada. Os testes de clique usam a demonstração existente.

## Correções e regressões

| Componente | Falha observada | Verificação |
| --- | --- | --- |
| [OmniAutoComplete](../../test/Omni.Blazor.Tests/Components/Inputs/OmniAutoCompleteTests.cs) | Enter podia confirmar o resultado anterior durante outra pesquisa. A troca para uma fonte local não invalidava a resposta remota. | A nova busca retira as opções antigas. Trocar a origem, definir um valor externamente, desabilitar ou bloquear a edição cancela a operação obsoleta. |
| [OmniSelect](../../test/Omni.Blazor.Tests/Components/Inputs/OmniSelectTests.cs) | Reabrir o menu permitia selecionar a página anterior. Mudar a versão do provedor deixava o menu aberto sem opções. O vínculo com o campo do formulário não acompanhava a troca de expressão. | A primeira página é renovada, a versão nova recarrega o menu e o componente sincroniza o campo com a classe base. O modo de leitura não oferece a ação de limpar. |
| [OmniMultiSelect](../../test/Omni.Blazor.Tests/Components/Inputs/OmniMultiSelectTests.cs) | Durante outra pesquisa as opções anteriores continuavam disponíveis. Um controle bloqueado ainda consultava a fonte. | A seleção existente fica preservada. As opções antigas saem da lista e o menu bloqueado não permite remover itens nem iniciar a consulta. |
| [OmniEntityPicker](../../test/Omni.Blazor.Tests/Components/Inputs/OmniEntityPickerTests.cs) | Trocar a fonte mantendo a chave preservava a entidade anterior. Uma nova chave ainda exibia o nome antigo. A grade aceitava clique e Enter na linha antiga enquanto aguardava a resposta. | A sincronização leva em conta a origem e o resolvedor. O cursor deixa de apontar para uma linha antiga durante a carga. O clique e Enter voltam a funcionar com a página atual. |
| [OmniDataForm](../../test/Omni.Blazor.Tests/Components/Forms/OmniDataFormTests.cs) | Cenário de integração com a lista dependente aberta durante a troca do país. | O teste controla a ordem das respostas e confirma que somente a opção do novo país pode preencher o campo dependente. |

Os controles anunciam o estado ocupado por meio de valores explícitos de `aria-busy`. A paginação adicional mantém as opções já carregadas da mesma consulta. Um provedor que ignore o token pode continuar executando. Os testes verificam que uma resposta superada não determina a seleção.

## Evidências locais

- A seleção de testes de OmniAutoComplete, OmniSelect, OmniMultiSelect, OmniEntityPicker e OmniDataForm passou em 128 casos. A biblioteca ganhou 21 casos. A primeira rodada reproduziu 12 falhas e a rodada de edição bloqueada reproduziu outras sete.
- A execução inicial da suíte completa falhou em `OmniReportViewerTests.GoAsync_OlderPageArrivesLast_KeepsLatestRequest` ao procurar o elemento `mark`. Os quatro testes de OmniReportViewer passaram isoladamente. Sem modificar o visualizador ou seus testes, a segunda execução de `dotnet test test/Omni.Blazor.Tests -c Release --no-build` passou em 2.760 casos. A causa da falha inicial continua indeterminada.
- Build Release do Server e dos testes de navegador sem erros ou avisos. A verificação de formatação dos arquivos C# alterados passou com aviso de carregamento do workspace.
- O gerador de manifesto foi executado sem diferenças em docs/components.json, llms.txt ou llms-full.txt.

## Navegadores

A seleção de 18 testes cobre os seletores, as consultas dependentes e a grade. Inclui dois testes novos de interação em controles bloqueados. A publicação local de WebAssembly foi feita sem o workload opcional wasm-tools.

| Navegador no Windows | Server | WebAssembly |
| --- | --- | --- |
| Chromium | 18/18 | 18/18 |
| WebKit | 18/18 | 18/18 |
| Firefox 159 com driver Playwright 1.65.2 | 17/18 | 17/18 |

Nos dois hosts, o Firefox 159 encerrou a página durante a execução do axe em `EntityPicker_selects_a_local_entity_and_dialog_is_accessible`, antes da escolha da linha. O encerramento também ocorreu no teste isolado com a publicação WebAssembly do lote 126. A causa continua indeterminada. Nenhuma regra do axe foi desativada.

Na comparação local com Firefox 153 e driver Playwright 1.62.0, os 18 cenários passaram em cada host, inclusive a análise do diálogo. As versões do projeto permaneceram inalteradas.
