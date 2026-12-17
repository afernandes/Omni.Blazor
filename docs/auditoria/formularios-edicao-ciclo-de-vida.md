# Formulários, edição e ciclo de vida

Auditoria de 16/12/2026 sobre o conteúdo integrado pelo PR #151. O Playground permanece pausado.

## Reprodução e regressões

| Cenário | Antes | Depois e cobertura |
| --- | --- | --- |
| Troca de EditContext durante o salvamento | Duas chamadas para a mesma instância. Ao alternar A, B e A, três chamadas | Uma por instância enquanto a chamada está em andamento. OmniFormTests cobre as duas sequências |
| OmniDataForm desabilitado, somente leitura ou em envio | A submissão nativa e a programática somavam duas chamadas por estado | Nenhum callback de envio nos três estados em OmniDataFormTests. A validação nativa ainda pode executar |
| Restauração do formulário e substituição de valor | A validação antiga sobrevivia à restauração. Uma edição atrasada podia notificar novamente o campo | OmniFormTests e OmniTextBoxTests verificam cancelamento, descarte de erro obsoleto e notificação apenas da edição atual |
| Edição no DataGrid | Linhas com valores iguais ou padrão não eram distinguidas corretamente. Uma rejeição perdia o texto | GridColumnWindowTests cobre linha ativa, correção, Escape e nova tentativa após falha ao salvar o lote. GridWindowBrowserTests verifica F2 e Enter |
| Registro de eventos concluído após descarte | Kanban e TagInput mantinham um listener cada. Numeric podia concluir o registro sem removê-lo | OmniKanbanTests, OmniTagInputTests e OmniNumericTests verificam liberação única. AdvancedDataEntryBrowserTests verifica três ciclos de navegação |
| Entrada internacional | Teclas de composição acionavam comandos e a formatação interferia no texto parcial. Backspace fragmentava caracteres | Testes de Numeric, MaskedTextBox, AutoComplete e TagInput cobrem composição. OmniVirtualKeyboardTests cobre acento combinado, bandeira e emoji com modificador e junção |

A proteção contra duplicação vale dentro do componente, pela identidade do objeto, durante a operação. Aplicações que precisam tolerar reenvios após reconexão, recarga ou abertura de outra aba devem implementar idempotência no servidor.

## Verificações locais

- Builds Release do showcase Server e WebAssembly sem erros ou avisos.
- 2.959 testes da biblioteca, 66 do gerador de manifesto e 42 dos scripts passaram. Verificações de segurança assíncrona e literais de localização aprovadas.
- 11 casos focados em cada combinação de Server e WebAssembly com Chromium, Firefox e WebKit. As 66 execuções passaram. Em DataFormBrowserTests, dois cliques, requestSubmit e Enter resultaram em uma confirmação no showcase. Os testes de componente verificam diretamente a quantidade de callbacks.
- A composição foi simulada por eventos do navegador. Não houve homologação de teclado físico ou IME do sistema operacional.

## Retenção no Chromium

No showcase Server local, a partir de TextBox, cada ciclo visitou Numeric e voltou a TextBox por Blazor.navigateTo. Foi guardada uma WeakRef para o primeiro campo numérico pronto de cada visita. Após duas coletas via HeapProfiler.collectGarbage em cada amostra, foram consultados Memory.getDOMCounters e Runtime.getHeapUsage.

| Ciclos | Campos anteriores ainda vivos | Nós DOM | Listeners JS | Heap JS usado em bytes |
| ---: | ---: | ---: | ---: | ---: |
| 2 | 0 | 3.438 | 41 | 2.616.676 |
| 7 | 0 | 3.438 | 41 | 2.706.448 |
| 12 | 0 | 3.438 | 41 | 2.812.036 |

Os campos observados foram coletados. O heap JS cresceu 195.360 bytes entre a primeira e a última amostra. Essa execução curta inclui a instrumentação e não permite atribuir o crescimento ao componente nem excluir vazamentos em sessões longas. O heap gerenciado do servidor não foi medido.
