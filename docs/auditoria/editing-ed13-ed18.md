# ED13 a ED18 — Validação de listas, seletores e entradas compostas

A base é o PR #222, com a biblioteca de ED12. O commit adicional `dc342c49` do PR ajusta apenas o ensaio de retenção de ED11. O Playground ficou pausado.

## ED13 a ED16 — Comportamento observado

| Lote | Componentes | Alterações |
| --- | --- | --- |
| ED13 | CheckBoxList, ListBox e MultiListBox | Atualizam a apresentação quando a validade muda. O grupo de caixas de seleção passa a expor o erro por `aria-invalid`. |
| ED14 | Lookup e MultiLookup | A validade do campo de chave chega ao combobox interno de Select ou MultiSelect. A validação própria do seletor tem precedência. O teste mantém a consulta pendente, verifica uma única chamada e confirma o resultado visível. |
| ED15 | EntityPicker e TreeSelect | Evitam renderizações redundantes. O TreeSelect registra a validade antes de construir o conteúdo e a expõe também no botão quando o painel está fechado. |
| ED16 | ColorPicker e MentionInput | O botão de cor e a área de texto expõem o erro. O campo de menções usa o papel nativo de caixa de texto multilinha e mantém `aria-controls` e `aria-activedescendant` apenas com sugestões presentes. O módulo de teclado verifica essa associação para interceptar as teclas. |

O mecanismo interno de ED12 continua conservador para subclasses e fragmentos personalizados. O teste de opção personalizada do MultiListBox verifica que a segunda mensagem aparece mesmo quando o campo continua inválido. Os testes dos nove controles, incluindo os dois modos da árvore, verificam a entrada e a saída do erro e a ausência de renderizações extras por notificação sem mudança de validade.

## ED17 — Auditoria dos 12 componentes restantes

Um único `EditContext` recebeu um erro de um campo externo. O ensaio comparou a marcação dos exemplos padrão antes e depois da notificação, normalizando somente os identificadores internos de eventos e de referências de elemento do bUnit. A marcação permaneceu igual em todos os casos. As contagens foram iguais em ED12 e ED18.

| Renderizações do bUnit por instância | Componentes |
| ---: | --- |
| 16 | OmniRecurrenceEditor |
| 2 | OmniRadioGroup, OmniHtmlEditor e OmniDataFormLookupEditor |
| 1 | OmniPromptInput, OmniQtyStepper, OmniRating, OmniSecurityCode, OmniSignaturePad, OmniSlider, OmniTagInput e OmniVirtualKeyboard |

O bUnit inclui atividade dos componentes internos. Esses números não equivalem a repinturas do navegador. O RecurrenceEditor compõe seletores e campos de data e número. É o primeiro candidato a investigação. RadioGroup, PromptInput e HtmlEditor aceitam conteúdo customizado. Em SecurityCode, SignaturePad, TagInput e HtmlEditor há trabalho de ciclo de vida após a renderização. Uma marcação estável no caso padrão não garante que um corte global de eventos preserve templates, foco, interop e fluxos de edição. ED17 manteve o comportamento desses 12 componentes e adicionou o teste de auditoria.

## ED18 — Formulários mistos

Cada conjunto de dez campos inclui uma instância de cada controle dos lotes ED13 a ED16 e uma segunda árvore em modo suspenso. O teste mede dez notificações no mesmo contexto. A primeira CheckBoxList e o primeiro MentionInput alternam entre erro e ausência de erro. A asserção exige 20 renderizações agregadas. As contagens iniciais incluem trabalho dos controles compostos.

Usamos a mesma saída de testes Release em duas pastas, trocando apenas `Omni.Blazor.dll` na pasta de controle. São cinco pares de processos com alternância da versão inicial. Medianas por lote de dez notificações, incluindo a infraestrutura do bUnit.

| Campos | Renders ED12 → ED18 | Bytes ED12 → ED18 | Tempo ED12 → ED18 (ms) |
| --- | ---: | ---: | ---: |
| 500 | 8.000 → 20 | 23.099.344 → 1.357.952 | 138,89 → 2,90 |
| 1.000 | 16.000 → 20 | 46.143.280 → 2.526.760 | 248,22 → 9,36 |

| Campos | Versão | 1 (ms) | 2 (ms) | 3 (ms) | 4 (ms) | 5 (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 500 | ED12 | 138,89 | 124,80 | 163,31 | 135,88 | 146,55 |
| 500 | ED18 | 2,90 | 3,02 | 2,57 | 2,83 | 3,32 |
| 1.000 | ED12 | 223,26 | 244,90 | 248,22 | 253,59 | 254,78 |
| 1.000 | ED18 | 9,03 | 9,36 | 9,50 | 9,48 | 9,09 |

As alocações são da thread do dispatcher, medidas com `GC.GetAllocatedBytesForCurrentThread()`. Não representam memória retida. Os tempos não são uma previsão de latência da interface. Não há limiar temporal dependente do hardware. O ensaio de descarte alterna ColorPicker e CheckBoxList, mantém 500 ou 1.000 validações pendentes, descarta os componentes e só então conclui os validadores. Nas duas versões, todos os tokens foram cancelados e nenhum erro tardio foi publicado.

## Verificação

- Os 19 testes novos passaram com ED18. Com a biblioteca ED12, 15 falharam e quatro já passavam. A suíte local em Release passou em 3.660 testes. O ApiCompat não encontrou quebra em relação a ED12. Formatação com código zero e aviso de carregamento do workspace. Verificadores de segurança assíncrona, tokens e localização aprovados.
- A matriz local passou em 62 testes por combinação, com Chromium, Firefox e WebKit em Server e Chromium e Firefox em WebAssembly. Foram 310 aprovações sem somar repetições. O filtro incluiu InputReliabilityBrowserTests, EntityPickerBrowserTests, SelectBrowserTests, FundamentalControlsBrowserTests e o caso de menções de AuditEvolutionBrowserTests. Na primeira execução do WebKit, o texto já havia sido substituído pelo JavaScript, mas o Blazor ainda não tinha removido a lista. A regressão agora aguarda o fechamento antes de conferir a remoção de `aria-controls`. A suíte direcionada do WebKit e o caso isolado nas cinco combinações passaram após a sincronização.
- O axe-core 4.10.3 em Chromium 160.0.8195.19 avaliou a publicação WASM em pt-BR a 1.366 × 850 nas rotas `label-link`, `selection-extras`, `select`, `entity-picker`, `colorpicker` e `mention-input`. A única violação inicial, `aria-allowed-role` em MentionInput, desapareceu. O axe manteve uma revisão inconclusiva de contraste na área de texto nas duas versões por possível sobreposição. No tema claro, os nove pontos amostrados retornaram o próprio textarea. A conversão das cores computadas para sRGB e o cálculo de luminância relativa deram 18,79:1 para o texto e 7,46:1 para o placeholder sobre o fundo. A verificação se limita ao estado amostrado. Não houve teste com leitor de tela.

## Reprodução

1. Compilar os testes em Release e copiar a saída para duas pastas. Substituir apenas a DLL da biblioteca na pasta de controle por aquela compilada em ED12. Executar em cada pasta `dotnet vstest Omni.Blazor.Tests.dll "--TestCaseFilter:FullyQualifiedName~MixedFormTests" "--Logger:console;verbosity=detailed"` e registrar as linhas `Mixed batch`. Alternar a ordem das versões em cinco pares. Duas asserções de renderização devem falhar no controle.
2. Para a auditoria dos 12 componentes e os testes funcionais, repetir com `"--TestCaseFilter:FullyQualifiedName~ValidationAuditTests|FullyQualifiedName~ExtendedValidationTests"`.
3. Publicar WebAssembly, preparar o site com `scripts/prepare_github_pages.py` sob `/Omni.Blazor` e executar `python scripts/measure_editing_validation.py <wwwroot> <resultado.json> <axe.min.js> --extended` para cada versão.
