# Edição e validação de formulários — ED07 a ED12

## ED07 — Inventário

A revisão estática de ED06 (`cb32c952`) encontrou 32 componentes com herança direta de `FormComponent<TValue>`. O inventário considera o Razor e os arquivos parciais correspondentes. A presença de `IsInvalid` indica uso do estado de validade. Sozinha, não prova que é seguro ignorar um evento.

| Grupo | Componentes |
| --- | --- |
| Já filtravam eventos redundantes (3) | OmniTextBox, OmniTextArea, OmniMaskedTextBox |
| Passam a filtrar eventos redundantes (8) | OmniNumeric, OmniPassword, OmniCheckBox, OmniSwitch, OmniSelect, OmniAutoComplete, OmniMultiSelect, OmniDatePicker |
| Outros usos diretos de IsInvalid, sem alteração (9) | OmniCheckBoxList, OmniColorPicker, OmniEntityPicker, OmniListBox, OmniLookup, OmniMentionInput, OmniMultiListBox, OmniMultiLookup, OmniTreeSelect |
| Sem leitura direta de IsInvalid ou ValidationMessages nos arquivos revisados (12) | OmniPromptInput, OmniQtyStepper, OmniRadioGroup, OmniRating, OmniRecurrenceEditor, OmniSecurityCode, OmniSignaturePad, OmniSlider, OmniTagInput, OmniVirtualKeyboard, OmniDataFormLookupEditor, OmniHtmlEditor |

O evento `EditContext.OnValidationStateChanged` alcança todos os inscritos. A versão anterior pedia uma renderização mesmo quando só outro campo mudava. A nova implementação ainda visita os inscritos e consulta a validade. O ganho medido está na redução do trabalho de renderização. Os demais componentes mantêm a política anterior até que seus conteúdos personalizados e efeitos sejam avaliados.

## ED08 e ED09 — Campos e seletores

Cada um dos oito componentes registra o estado inválido exibido na última renderização. Apenas a atualização disparada pela validação usa esse dado. A entrada do usuário, os parâmetros, a publicação do valor e a execução dos validadores continuam independentes. O método compartilhado tem visibilidade `private protected`. Subclasses externas e conteúdo personalizado mantêm a atualização completa, pois podem exibir o texto das mensagens.

Os testes alternam entre válido, inválido, outra mensagem com validade inalterada e válido novamente. Verificam `aria-invalid` e as contagens por transição. O bUnit registra dois renders por transição no MultiSelect composto e um nos demais. A troca de mensagem sem mudança de validade deixa de provocar renders nos oito casos padrão. Rótulo personalizado e classe derivada continuam exibindo a segunda mensagem.

As regressões dos três seletores mantêm uma consulta pendente durante uma alteração de validade. Verificam uma chamada ao provedor, indicação de erro e resultado visível após a conclusão.

## ED10 — Datas e horários

O DatePicker mantém a digitação parcial ao receber uma notificação de erro e exibe o novo valor quando o modelo o substitui. TimePicker e DateRangePicker implementam a integração com o formulário separadamente. Em ED06, dois testes de horário marcaram o formulário como alterado após troca de campo ou descarte durante `TimeChanged`. O teste de intervalo publicou o fim no novo campo após uma troca durante `FromChanged`.

O TimePicker agora confere a edição vigente, o valor, o contexto e a identidade do campo antes de notificar. O DateRangePicker verifica a vinculação após cada callback antes de continuar o par, notificar ou fechar o painel. O teste positivo de horário confirma uma notificação para uma edição vigente.

## ED11 — Volume e ciclo de vida

O controle e a versão atual usam o mesmo assembly de testes em Release, substituindo somente `Omni.Blazor.dll` pela versão de ED06 no controle. Nas 25 regressões novas de componente, 14 falharam em ED06 e 11 já passavam. Todas as 25 passaram em ED12.

Foram cinco pares de execuções em processos separados, alternando a versão inicial. A tabela mostra as medianas de dez notificações por execução. Nos 300 seletores (100 de cada tipo), nenhum campo muda de validade. Nos formulários de 500 e 1.000 controles, metade CheckBox e metade Switch, dois campos alternam entre erro e ausência de erro a cada evento.

| Campos | Renders ED06 → ED12 | Bytes ED06 → ED12 | Tempo ED06 → ED12 (ms) |
| --- | ---: | ---: | ---: |
| 300 | 4.000 → 0 | 17.702.088 → 624.000 | 72,34 → 10,39 |
| 500 | 5.000 → 20 | 9.751.840 → 1.161.744 | 44,95 → 9,72 |
| 1.000 | 10.000 → 20 | 19.444.352 → 2.203.064 | 122,00 → 13,12 |

| Campos | Versão | 1 (ms) | 2 (ms) | 3 (ms) | 4 (ms) | 5 (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 300 | ED06 | 72,34 | 76,53 | 58,21 | 68,02 | 78,59 |
| 300 | ED12 | 12,00 | 8,77 | 10,39 | 11,22 | 9,22 |
| 500 | ED06 | 46,47 | 40,90 | 44,96 | 44,95 | 36,83 |
| 500 | ED12 | 10,37 | 9,41 | 10,37 | 9,72 | 9,69 |
| 1.000 | ED06 | 122,00 | 114,15 | 126,52 | 123,85 | 106,87 |
| 1.000 | ED12 | 14,81 | 11,86 | 13,12 | 13,65 | 9,80 |

As alocações são os bytes da thread do dispatcher entre as leituras de `GC.GetAllocatedBytesForCurrentThread()`. A medição inclui a infraestrutura do bUnit. Não representa o heap total nem o tempo de resposta do navegador. O critério de regressão é a contagem de renderizações, sem limite temporal dependente da máquina.

Nas duas versões e nos dois tamanhos, todos os tokens de 500 ou 1.000 validadores simultaneamente pendentes foram cancelados ao descartar os componentes. Nenhum resultado tardio chegou ao formulário. Em ensaio separado, o teste mantém o `EditContext` vivo, descarta o host bUnit, força uma coleta e consulta referências fracas dos CheckBoxes. Nenhum permaneceu vivo nas cinco rodadas de cada versão. Esse ensaio cobre retenção pelo contexto após descarte, sem concluir sobre outras fontes de retenção.

## ED12 — Acessibilidade e regressão

- O axe-core 4.10.3 com Chromium 160.0.8195.19 analisou as páginas publicadas em WebAssembly, em pt-BR, a 1.366 × 850, no estado inicial. Rotas sob `/showcase/` — `numeric`, `textbox`, `checkbox-switch-radio`, `select`, `selection-extras`, `datepicker` e `form-validation`. Em ED06 houve um caso de `heading-order` na última página. Os três títulos de exemplos agora usam h2 após o h1. Em ED12 nenhuma das sete páginas teve violações ou regras inconclusivas. A análise automatizada não cobre o uso com leitores de tela.
- A suíte Release passou em 3.641 testes de componente e unidade. ApiCompat não apontou incompatibilidade com ED06. A verificação de formato dos arquivos C# modificados terminou com código zero e aviso de carregamento do workspace. Os verificadores de segurança assíncrona, tokens e localização passaram.
- A matriz local executou 74 testes direcionados por combinação em Server (Chromium, WebKit e Firefox) e WebAssembly (Chromium e Firefox), totalizando 370 aprovações. O filtro incluiu `InputReliabilityBrowserTests`, `CalendarInteractionBrowserTests`, `EditingRegressionBrowserTests`, `SelectBrowserTests` e `FundamentalControlsBrowserTests`. A publicação local do WebAssembly usou o SDK sem a carga opcional wasm-tools.
- A verificação de acessibilidade do PR #221 identificou separadamente um alvo pequeno no Scheduler. O commit `df352104` corrigiu o botão de eventos excedentes da visão mensal. A altura medida em Chromium passou de 17,94 px para 24 px. O teste do botão falhou no site de controle e passou com o CSS recompilado. O ajuste de CSS é independente dos números de renderização acima. Após recompilar os dois hosts com esse ajuste, as regressões do botão e da hierarquia de títulos passaram nas cinco combinações, em uma rodada separada. No CI de Server Chromium, a troca do DOM pré-renderizado interrompeu a rolagem do teste do Scheduler. Os dois testes agora aguardam o sinal de foco da navegação interativa. O caso do Scheduler passou três vezes no Chromium Server com desaceleração de CPU de 4×. A dupla passou novamente nas cinco combinações.

### Reprodução

1. Compilar os testes em Release e executar `dotnet test test/Omni.Blazor.Tests -c Release --filter "FullyQualifiedName~EditingScaleTests" --logger "console;verbosity=detailed"`. Para comparar, copiar a saída para duas pastas, substituir apenas a DLL da biblioteca em uma delas pela compilada em ED06 e usar `dotnet vstest Omni.Blazor.Tests.dll --TestCaseFilter:FullyQualifiedName~EditingScaleTests "--Logger:console;verbosity=detailed"` em cada pasta. Os três testes de contagem devem falhar no controle.
2. Publicar o WASM, preparar o site com `scripts/prepare_github_pages.py` sob `/Omni.Blazor` e executar `python scripts/measure_editing_validation.py <wwwroot> <resultado.json> <axe.min.js>` em cada versão com Playwright e Chromium instalados.
