# Edição de dados — ED01 a ED06

## Escopo e método

A comparação parte de NV24 (`d06c5b87`). A execução usa duas publicações Release do mesmo Showcase WebAssembly, preparadas com caminho base `/Omni.Blazor/`, sem a carga opcional wasm-tools. O Playground continua pausado e não houve mudança nas opções de recuperação de rascunhos.

| Cenário | [NV24](editing-ed06-before.json) | [ED06](editing-ed06-after.json) |
| --- | --- | --- |
| ED01 · Módulo do teclado retido até a primeira interação | Aceita o clique antes de ter ouvinte e termina em `a` | Teclas inertes até a montagem, depois termina em `1a` |
| ED02 · Digitar `abcd` no campo vazio com Clearable | O elemento é substituído, perde o foco e mantém só `a` | O mesmo elemento mantém o foco e `abcd` |
| ED03 · Salvar seleção e recolher o intervalo original | Restaura texto vazio | Restaura `original` |
| ED03 · Substituir o HTML enquanto outro campo recebe foco | A restauração desloca o foco para o editor | O foco permanece no outro campo |
| ED04 · Composição em `AAA-9999` com acentos decompostos e letra suplementar | `CA` | `ÇÁ𐐀-1234` |
| ED06 · axe-core 4.10.3 em quatro páginas | 0 violações e 0 regras incompletas | 0 violações e 0 regras incompletas |

### ED01 e ED02 — Digitação e foco

O teste no Chromium atrasa a entrega do módulo do teclado e aplica desaceleração de CPU de 4× antes da interação. Em NV24, a tecla visível recebe o primeiro clique enquanto o módulo está retido. Agora o painel começa com `inert` e `aria-busy`. A página libera o clique apenas depois de instalar os ouvintes. Não há fila de teclas clicadas durante a inicialização. Essa sequência reproduz o sintoma de perda do primeiro caractere, sem demonstrar a causa do episódio anterior no GitHub.

O OmniTextBox mantém o grupo quando Clearable está habilitado. Campos imediatos sem ícones preservam os atributos de entrada no próprio input, inclusive quando a ação de limpar está visível. A regressão cobre digitação, limpeza com mouse e nova digitação. Os testes também verificam identidade do elemento, nome acessível, edição diferida e validação.

### ED03 — Editor HTML

Uma confirmação iniciada no blur não deve limpar o estado de uma edição recebida enquanto o consumidor aguarda ValueChanged. O cenário controlado com duas edições publicava apenas `first` em NV24 e agora publica `first` e `latest`. A seleção salva passa a usar uma cópia do intervalo. A substituição do HTML descarta essa cópia. A suíte cobre colagem de fragmento sanitizado, desfazer, refazer e descarte repetido dos ouvintes.

### ED04 — Máscaras e composição

O navegador e a implementação .NET normalizam o texto em NFC. Os espaços da máscara usam valores escalares Unicode. A posição do cursor continua expressa nas unidades UTF-16 exigidas pelo DOM. Máscaras com letras ou posições alfanuméricas passam a limitar o conteúdo pelo formato em vez de usar o comprimento da máscara como limite UTF-16 nativo. Máscaras exclusivamente numéricas preservam o limite nativo. O teste envia eventos sintéticos de composição, remove uma letra suplementar junto a um separador e desfaz a operação. Um valor escalar pode ser apenas parte de um grafema. O ensaio não cobre todos os sistemas de escrita nem substitui homologação com IME físico.

## ED05 — Validação em formulários extensos

A mesma montagem de testes foi executada em duas cópias isoladas da saída de Release. A única DLL substituída na cópia de controle foi Omni.Blazor.dll por sua versão NV24. Cada amostra inicia um processo de teste independente. A ordem foi alternada a cada par, começando por NV24. O teste `EditingVolumeTests.NotifyValidationStateChanged_TwoHundredFields_RendersOnlyChangedValidity` monta 100 OmniTextArea e 100 OmniMaskedTextBox com um EditContext comum. Alterna a validade de dois campos em dez notificações.

| Métrica por lote de dez notificações | NV24 | ED06 | Redução |
| --- | ---: | ---: | ---: |
| Renderizações adicionais em cada execução | 2.000 | 20 | 99% |
| Bytes alocados na thread medida em cada execução | 8.662.944 | 560.848 | 93,5% |
| Mediana do tempo local | 41,13 ms | 11,21 ms | 72,7% |

| Par | NV24 em ms | ED06 em ms |
| --- | ---: | ---: |
| 1 | 41,13 | 8,68 |
| 2 | 51,59 | 11,06 |
| 3 | 53,18 | 11,21 |
| 4 | 39,70 | 17,10 |
| 5 | 38,31 | 11,41 |

Os dois componentes verificam a mudança de validade antes de redesenhar um campo em resposta à notificação de validação. As classes derivadas mantêm o comportamento anterior. A asserção de 20 renderizações falhou nas cinco execuções de controle e passou nas cinco atuais. Há testes independentes de exibição e remoção do erro. Os tempos e as alocações incluem a infraestrutura bUnit. A alocação medida não é memória retida nem memória total do processo. Não há limiar de tempo dependente do hardware na suíte.

## ED06 — Regressões e reprodução

- 3.616 testes unitários aprovados em Release e ApiCompat sem quebra em relação a NV24.
- 87 testes direcionados em cada combinação de Server com Chromium, Firefox e WebKit e de WebAssembly com Chromium e Firefox. Total de 435 aprovações, sem contar pilotos e repetições. A seleção cobre EditingRegression, HtmlEditorPaste, VirtualKeyboard, VirtualKeyboardTerminal, VirtualKeyboardIntegration, InputTiming, InputReliability, MaskedInput e FundamentalControls.
- A análise automática com axe foi feita em Chromium nas páginas virtual-keyboard, textbox, masked e html-editor em repouso. Não houve homologação com leitores de tela ou aparelhos físicos.
- Verificação de formatação dos arquivos C# alterados com saída zero e aviso de carregamento do workspace. Passaram as verificações de segurança assíncrona, tokens, localização e espaços em branco.

Usar Python com Playwright e Chromium e os dois diretórios wwwroot preparados com `scripts/prepare_github_pages.py`. A variável `$axe` contém o caminho local de axe.min.js.

```powershell
python -B scripts/measure_editing_runtime.py $nv24 editing-ed06-before.json $axe
python -B scripts/measure_editing_runtime.py $ed06 editing-ed06-after.json $axe
dotnet test test/Omni.Blazor.Tests -c Release --filter FullyQualifiedName~EditingVolumeTests --logger "console;verbosity=detailed"
```
