# ED19 a ED24 — Validação dos 32 editores

Base de comparação — ED18, commit `672cce39`. Os lotes mantêm a assinatura pública e o Playground pausado.

## ED19 a ED23 — Alterações

A revisão anterior encontrou 12 componentes cujo conteúdo padrão permanecia igual após um aviso de validação de outro campo. Agora eles usam o controle de validade interno já adotado nos demais editores. O componente registra a validade exibida e evita o pedido de renderização disparado pela validação quando o estado continua igual. As notificações ainda chegam aos inscritos do `EditContext`. A edição, as mudanças de parâmetros e os eventos dos controles seguem seus próprios fluxos.

| Lote | Escopo e evidência |
| --- | --- |
| ED19 | O RecurrenceEditor indica erro no grupo. A regressão verifica que uma expressão CRON digitada permanece no editor sem alterar o modelo quando um erro chega. |
| ED20 | QtyStepper, Rating e Slider expõem a validade no grupo ou controle deslizante. A troca de campo no QtyStepper abandona o erro antigo. No Slider com intervalo, os dois controles refletem o erro e preservam os valores. |
| ED21 | RadioGroup, SecurityCode e TagInput propagam o estado ao grupo, aos dígitos e ao campo de entrada. O teste do grupo de opções verifica a atualização de conteúdo personalizado ao mudar apenas o texto do erro. |
| ED22 | PromptInput, SignaturePad e VirtualKeyboard expõem o erro na área de texto, no canvas e no grupo de teclas. O PromptInput também encaminha a indicação à área de texto do MentionInput quando há um provedor de menções. |
| ED23 | HtmlEditor indica a falha no modo ativo de edição visual ou código-fonte. DataFormLookupEditor encaminha a validade ao seletor de chaves. |

Subclasses e controles com conteúdo personalizado que possa depender das mensagens continuam recebendo atualizações completas. Isso inclui RadioGroup com `ChildContent`, PromptInput com `Actions`, HtmlEditor com barra personalizada e os templates do lookup. Os números dos controles padrão não devem ser extrapolados para esses casos.

### Notificação de um campo alheio

No ensaio de ED17 com o mesmo erro externo e um exemplar padrão de cada tipo, os 12 componentes somaram 30 renderizações em ED18 e zero em ED24. A marcação visível permaneceu igual em ambas as versões. O contador do bUnit pode incluir atividade interna dos componentes compostos.

| Componentes | ED18 por exemplar | ED24 por exemplar |
| --- | ---: | ---: |
| RecurrenceEditor | 16 | 0 |
| RadioGroup, HtmlEditor e DataFormLookupEditor | 2 | 0 |
| QtyStepper, Rating, Slider, SecurityCode, TagInput, PromptInput, SignaturePad e VirtualKeyboard | 1 | 0 |

## ED24 — Formulários mistos

Cada grupo de 32 campos inclui uma instância de cada tipo derivado de `FormComponent<TValue>`, inclusive o adaptador interno de lookup do DataForm. Em dez notificações, um Switch e um QtyStepper alternam entre erro e ausência de erro. O número esperado é 20 renderizações, independentemente do tamanho. Os campos compartilham o contexto e têm identificadores distintos.

O ensaio usa os mesmos binários de teste em duas pastas, substituindo somente `Omni.Blazor.dll` pela versão ED18 no controle. As tabelas registram medianas de cinco pares de processos com alternância da versão inicial e os tempos de cada execução.

| Campos | Renderizações ED18 → ED24 | Bytes ED18 → ED24 | Tempo ED18 → ED24 (ms) |
| --- | ---: | ---: | ---: |
| 32 | 310 → 20 | 24.001.064 → 194.160 | 75,12 → 7,25 |
| 512 | 4.810 → 20 | 388.248.328 → 1.552.120 | 313,70 → 4,15 |
| 1.024 | 9.610 → 20 | 779.059.400 → 2.998.520 | 1.009,26 → 6,05 |

| Campos | Versão | 1 (ms) | 2 (ms) | 3 (ms) | 4 (ms) | 5 (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 32 | ED18 | 84,31 | 75,12 | 68,53 | 71,80 | 80,54 |
| 32 | ED24 | 7,38 | 7,43 | 6,84 | 7,25 | 6,88 |
| 512 | ED18 | 391,93 | 310,63 | 274,10 | 313,70 | 383,60 |
| 512 | ED24 | 6,03 | 3,55 | 3,28 | 4,15 | 6,18 |
| 1.024 | ED18 | 1.686,98 | 969,54 | 1.009,26 | 804,78 | 1.093,40 |
| 1.024 | ED24 | 30,00 | 6,05 | 5,80 | 6,31 | 6,05 |

As contagens são o critério automatizado de regressão. Os tempos incluem o bUnit e podem variar com a ordem dos casos, o aquecimento e a carga da máquina. Com 1.024 campos, ED24 variou entre 5,80 e 30,00 ms. Esses valores não permitem inferir a latência do navegador. Os bytes alocados vêm de `GC.GetAllocatedBytesForCurrentThread()` no dispatcher e incluem o trabalho de teste durante o lote.

### Descarte e regressões

O teste separado de retenção cria uma instância de cada tipo, guarda referências fracas, descarta os componentes e o host e executa coleta com espera pelos finalizadores, mantendo o contexto vivo. Nas duas versões, nenhuma das 32 instâncias ficou retida em qualquer um dos cinco pares. A verificação cobre esse caminho de descarte no bUnit, sem medir o heap JavaScript ou o consumo de uma aplicação em produção.

- A suíte local Release passou nos 3.682 testes. Dos 22 novos testes, 19 falharam na biblioteca anterior e os 22 passaram em ED24. A auditoria preexistente de ED17 também passou nas duas versões.
- ApiCompat não encontrou incompatibilidade com ED18. O formatador terminou com código zero e aviso de carregamento do workspace. Passaram as verificações de segurança assíncrona, tokens, localização e espaços em branco.
- Foram 76 testes por combinação no Server com Chromium, WebKit e Firefox e na publicação WebAssembly com Chromium e Firefox, totalizando 380 aprovações. A seleção incluiu InputReliability, RecurrenceEditor, VirtualKeyboard, VirtualKeyboardIntegration, EditingRegression, HtmlEditorPaste, DataForm e FundamentalControls. A publicação local usou o SDK sem a carga opcional wasm-tools.
- O axe-core 4.10.3 no Chromium 160.0.8195.19 não encontrou violações nas 11 páginas em estado inicial, em pt-BR e 1.366 × 850, antes e depois. Houve uma regra inconclusiva nas duas versões. O axe não classificou o símbolo de menos dos botões do QtyStepper como texto. A verificação complementar no estado padrão usou as cores computadas convertidas em sRGB e a luminância relativa. Nos cinco botões de redução habilitados, o contraste medido foi 18,79:1 no tema claro e 15,83:1 no escuro. Sem teste manual com leitor de tela.

### Reprodução

1. Compilar em Release e copiar a saída da suíte para duas pastas. Na pasta de controle, substituir somente a DLL da biblioteca pela compilada em ED18.
2. Executar `dotnet vstest Omni.Blazor.Tests.dll "--TestCaseFilter:FullyQualifiedName~EditorValidationMatrixTests" "--Logger:console;verbosity=detailed"` em cada pasta, alternando a ordem das versões em cinco pares. Registrar as linhas `Editor batch`. Esperam-se três falhas de contagem no controle. Para a comparação funcional, incluir também `EditorValidationBehaviorTests` e `ValidationAuditTests` no filtro.
3. Publicar o WebAssembly, preparar o site com `scripts/prepare_github_pages.py` no caminho `/Omni.Blazor` e executar `python scripts/measure_editing_validation.py <wwwroot> <resultado.json> <axe.min.js> --remaining` em cada versão. O script lista as 11 rotas de showcase e requer Playwright e Chromium instalados.
