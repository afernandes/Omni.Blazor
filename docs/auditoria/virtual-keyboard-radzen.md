# Teclado virtual do Omni.Blazor e Radzen

Revisão de comportamento para terminais de autoatendimento, quiosques e PDV. Referências do [Omni em e674ad3](https://github.com/afernandes/Omni.Blazor/tree/e674ad3c9af0b766170ce09f5015a46c4f68fc3e), da [demonstração](https://blazor.radzen.com/virtual-keyboard), do [componente Radzen](https://github.com/radzenhq/radzen-blazor/blob/e11a39b2ba28d0855302f36d96bb31dbc1b10e5d/Radzen.Blazor/RadzenVirtualKeyboard.razor.cs) e do [módulo de interação do Radzen](https://github.com/radzenhq/radzen-blazor/blob/e11a39b2ba28d0855302f36d96bb31dbc1b10e5d/Radzen.Blazor/wwwroot/Radzen.Blazor.js) em e11a39b.

## Decisão recomendada

Manter o teclado atual com vínculo direto, ideal para PIN e entrada sequencial. Acrescentar um modo opcional para formulários. Um único teclado deve poder atender nome, quantidade e observações sem o consumidor controlar qual campo está ativo. A troca de foco e a seleção têm prioridade sobre novos desenhos de teclas.

| Cenário | Omni hoje | Radzen observado | Decisão |
| --- | --- | --- | --- |
| Destino | FormComponent de string com Value, ValueChanged e OnKeyPress | ChildContent delimita os campos editáveis. No modo fixo em linha usa também o último ou primeiro elegível | Preservar o vínculo direto. Escopo de campos explícito e isolado por instância |
| Edição | Concatena ao final e remove o último grafema | Substitui seleção e tenta restaurar o cursor. Sem seleção suportada recorre ao fim | Implementar seleção, inclusive Backspace, sem dividir grafemas |
| Exibição | Em linha, visibilidade decidida pela aplicação | Bottom, Top, Auto e Inline com abertura por foco | Manter Inline por padrão no uso atual. Garantir que o campo permaneça visível |
| Numérico | Numeric contém dígitos, espaço vazio e apagar | Numpad com separador cultural ou explícito. All combina teclado e numérico | Preservar Numeric para PIN. Oferecer decimal separado, sem contornar o parser do campo |
| Internacionalização | Standard com ç, Email com .com, Shift, símbolos e larguras personalizadas | Qwerty, Qwertz, Azerty, linhas personalizadas e camada Shift | Conservar os layouts existentes. Adicionar variantes sob demanda |
| Confirmação | OnEnter sem mudar Value | Enter em textarea insere quebra de linha. Nos demais confirma alteração e emite eventos de teclado | Especificar confirmação única e comportamento de fechamento |
| Acessibilidade | Grupo nomeado, botões nativos, aria-pressed e bloqueio Disabled/ReadOnly | Grupo nomeado, rótulos por ação e botões com tabindex negativo | Preservar acesso por teclado físico e testar foco, leitores de tela e toque |

## Evidências e limites

- [OmniVirtualKeyboard.razor, linhas 195–229](../../src/Omni.Blazor/Components/Inputs/OmniVirtualKeyboard.razor#L195) usa SetValueAsync e concatena current + text. [RemoveLastGrapheme](../../src/Omni.Blazor/Components/Inputs/OmniVirtualKeyboard.razor.cs) preserva caracteres compostos. No código examinado do Radzen, Backspace sem seleção decrementa um índice UTF-16. Evitar reproduzir esse comportamento.
- [Layouts](../../src/Omni.Blazor/Models/VirtualKeyboardLayouts.cs#L80) e [contrato dos eventos](../../src/Omni.Blazor/Models/VirtualKeyboardModels.cs) são públicos. Em sonda bUnit temporária, Value igual a ab e MaxLength igual a 2, a tecla c manteve ab, sem ValueChanged, mas OnKeyPress.Text informou c. Há ambiguidade entre tentativa e inserção. Documentar a distinção e considerar um indicador aditivo de inserção, preservando consumidores atuais.
- Os 29 casos existentes de [OmniVirtualKeyboardTests](../../test/Omni.Blazor.Tests/Components/Inputs/OmniVirtualKeyboardTests.cs) passaram em .NET 10 no Windows, no commit 6cd0bca com os mesmos arquivos do teclado de e674ad3. A sonda passou separadamente junto com esses 29 casos. Ela caracteriza a implementação e não fixa a decisão futura de API.
- Chrome automatizado recebeu HTTP 403 na navegação direta. Com o HTML obtido por HTTP e o JavaScript oficial executado localmente, selecionar os índices 6 a 8 de “Batch 42” e tocar a produziu “Batch a”, foco preservado e cursor 7. Mudando para Notes, a seguido de Enter produziu a e uma quebra de linha sem alterar o nome. A reprodução isolou o DOM. Não validou sincronização com o circuito remoto, CSS, leitor de tela ou dispositivo físico.

## Sequência proposta e regressões obrigatórias

1. **Contrato e compatibilidade.** Separar a lógica hoje em @code para o arquivo parcial. Compartilhar a apresentação das teclas. Avaliar um contêiner dedicado para evitar que o teclado registre um segundo campo no EditContext. Testar o uso atual sem JS, eventos, modificadores, MaxLength com espaço e .com, e componentes desabilitados.
2. **Foco e seleção.** Serviço de interop tipado e módulo isolado por instância. Guardar o destino antes da interação por toque, revalidar a cada tecla e liberar listeners no descarte. Testar dois grupos, campos removidos, somente leitura, seleção parcial, emoji, acentos combinados, toques rápidos e troca de foco. Campos comuns de texto e área de texto primeiro.
3. **Integração dos campos.** Reusar a via de entrada do controle. Evitar escrever simultaneamente no DOM e em ValueChanged. Testar alteração imediata e por confirmação, validação por campo, Enter único, múltiplas linhas, máscaras, PIN com zero inicial e números em pt-BR e en-US. Verificar o valor do modelo além do texto exibido.
4. **Posicionamento e acessibilidade.** Integrar à infraestrutura de overlays, com fechamento por Escape e toque externo. Testar rolagem, zoom, rotação, diálogo, teclado do sistema, restauração de foco e operação física. Não esconder o teclado nativo globalmente.
5. **Layouts e homologação.** Avaliar teclado combinado em telas largas e layouts internacionais. Cobrir temas, densidades, RTL e alvos de toque. Executar regressões em Server e WebAssembly nos navegadores suportados, mais toque real em Android e iOS. Atualizar o Showcase e regenerar o manifesto quando a API mudar. Manter o Playground pausado.

## Verificação do Showcase local

Build Debug do Forneria.Demo em 6cd0bca sem avisos ou erros. Chrome com toque emulado no Windows, host Server, rota /showcase/virtual-keyboard, exemplo QWERTY padrão. Em duas execuções, tocar a e b, selecionar o intervalo [0, 1) na caixa somente leitura e tocar c resultou em abc. A caixa deixou de ter foco. É coerente com o vínculo direto documentado. No novo modo, em um campo editável, o resultado esperado é cb com cursor após c. A caixa somente leitura deve continuar protegida no modo por foco.

| Largura da janela em px CSS | Menor largura de tecla | Menor altura | Teclas com largura abaixo de 24 px |
| ---: | ---: | ---: | ---: |
| 1366 | 53,00 | 52 | 0 |
| 768 | 56,30 | 46 | 0 |
| 390 | 26,69 | 46 | 0 |
| 375 | 25,19 | 46 | 0 |
| 360 | 23,69 | 46 | 30 |
| 320 | 19,69 | 46 | 37 |

Medidas por getBoundingClientRect dos botões visíveis do teclado padrão. Em 320 px a distância horizontal entre o início das duas primeiras teclas foi 24,69 px. A largura isolada não determina conformidade. A composição do Showcase influencia a área disponível. Priorizar um teste de ergonomia já no primeiro lote, comparando a largura total disponível no terminal com a área interna do exemplo. Avaliar reduzir margens externas e separar ações em linha própria antes de reduzir letras. Em telas estreitas, manter o teclado numérico separado do alfanumérico.

## Implementação posterior à auditoria

O [guia de uso](../virtual-keyboard.md) descreve o contrato da branch. A análise acima registra a linha de base anterior.

| Lote | Entrega | Regressão principal |
| --- | --- | --- |
| VK01 | Separação da lógica em arquivo parcial | Vínculo direto sem interop |
| VK02 | Indicador ValueChanged nos argumentos da tecla | Limite com letra e sequência .com |
| VK03 | OmniVirtualKeyboardScope compartilhado e registro descartável | Dois campos e importação tardia após descarte |
| VK04 | Seleção, cursor, Backspace e beforeinput | Substituição, emoji composto e edição cancelada |
| VK05 | Texto, área de texto, senha e Enter contextual | Foco preservado e destino independente |
| VK06 | Numeric, Decimal, cultura e controles com máscara | Separador pt-BR/en-US, troca de cultura, zero inicial e valor do modelo |
| VK07 | Inline, Top, Bottom e Auto | Escape, botão Fechar, troca de foco e limites da janela |
| VK08 | Espaçamento responsivo e modificadores acessíveis | Teclas com largura mínima de 24 px e altura de 44 px no painel padrão em 320 e 360 px |
| VK09 | QWERTZ, AZERTY e Combined | Ordem das letras, dígitos com Shift e alternância preservando o texto |
| VK10 | Showcase, manifesto, documentação e homologação automatizada | Testes com a página interativa nos hosts Server e WebAssembly |

Na implementação com escopo, a sequência da linha de base agora resulta em cb e mantém o foco no campo editável. Para painéis flutuantes foi usada a camada superior nativa do navegador com posicionamento fixo de reserva. O código não move os elementos para fora da árvore do Blazor. O JavaScript está no módulo de entradas e a inscrição usa ElementRegistration, incluindo descarte de respostas tardias.

A primeira matriz local detectou arquivos estáticos inconsistentes ao alternar configurações durante a execução do host WebAssembly. A validação final usa hosts compilados em Release, sem misturar saídas de Debug no servidor. O teste de tamanho aguarda o posicionamento do controle na página responsiva e verifica as dimensões e limites horizontais de cada tecla. A cobertura é de navegadores automatizados em Windows. Não constitui homologação de leitores de tela, dispositivos físicos, teclados nativos ou de todas as combinações de densidade, idioma e tema.

### Resultado da homologação local

Base integrada d6b4170. Os dois hosts compilaram em Release sem erros. A suíte Omni.Blazor.Tests passou com 3.363 casos, sem falhas ou testes ignorados. O manifesto registra 220 componentes.

| Host | Motor | Cenários de teclado aprovados |
| --- | --- | ---: |
| Server | Chromium | 11 de 11 |
| Server | Firefox | 11 de 11 |
| Server | WebKit | 11 de 11 |
| WebAssembly | Chromium | 11 de 11 |
| WebAssembly | Firefox | 11 de 11 |

São 11 cenários em cinco ambientes, com resultados consolidados por caso. A primeira execução em Release leu a geometria antes da estabilização em WebKit e Firefox WebAssembly. Após ajustar o posicionamento e a espera do teste, o conjunto WebKit foi reexecutado inteiro e as duas medições foram repetidas nos outros quatro ambientes. Nenhum limite foi reduzido. Em Firefox WebAssembly os nove casos funcionais da execução inicial e os dois de geometria repetidos compõem o total.

## Segunda etapa de homologação do teclado compartilhado

| Lote | Cenário | Evidência automatizada |
| --- | --- | --- |
| VK11 | Teclado em diálogo, drawer temporário e popover aninhado | Escape fecha o teclado antes do contêiner. O valor do campo externo é preservado. |
| VK12 | Controle opcional do teclado do dispositivo | O teste alterna SuppressNativeKeyboard e verifica inputmode, escopo vizinho e teclado decimal. |
| VK13 | Digitação rápida, latência e reconexão | Uma sequência de 18 caracteres verifica a contagem de eventos. No Server, outra de 20 mantém os envios WebSocket em fila até o fim da digitação, libera os dados, interrompe a conexão e confere a edição após restabelecê-la. |
| VK14 | Repetição opcional | O teste mantém Backspace pressionado, verifica mais de uma exclusão, solta e confere o próximo clique. Outro envia pointercancel antes do primeiro disparo. |
| VK15 | Edição e navegação | Caps Lock, setas sobre emoji composto, próximo e anterior no mesmo escopo, com reinício das maiúsculas ao mudar de destino. |
| VK16 | Direção, foco, temas e dimensões | Painel em tema claro com LTR e escuro com RTL. A verificação de cada densidade cobre largura, altura e recorte. A varredura axe é feita no painel ao fim de cada sequência. |

A implementação deixa o controle de teclado nativo, a repetição e a barra de edição desligados por padrão. Os layouts latinos predefinidos preservam a ordem visual das teclas no contexto RTL. O movimento das setas segue a direção do campo, sem tentar reproduzir a ordem visual de cada trecho em textos bidirecionais mistos.

A simulação de atraso verifica a ordem e a entrega das mensagens, sem medir a latência de uma rede externa. A reconexão recupera um circuito existente. O teste não abrange reinício do servidor ou perda definitiva do circuito. A automação de inputmode comprova o atributo solicitado, sem demonstrar o comportamento de cada sistema operacional móvel.

### Evidências dos lotes VK11–VK16

O teclado padrão tinha a sequência numérica invertida em contexto RTL. As capturas finais do Chromium mostram a ordem corrigida, com Caps Lock ativo e foco visível.

| Densidade | Claro, LTR | Escuro, RTL |
| --- | --- | --- |
| Compacta | [Captura](evidencias/virtual-keyboard-vk16/light-ltr-compact.png) | [Captura](evidencias/virtual-keyboard-vk16/dark-rtl-compact.png) |
| Confortável | [Captura](evidencias/virtual-keyboard-vk16/light-ltr-comfortable.png) | [Captura](evidencias/virtual-keyboard-vk16/dark-rtl-comfortable.png) |
| Espaçosa | [Captura](evidencias/virtual-keyboard-vk16/light-ltr-spacious.png) | [Captura](evidencias/virtual-keyboard-vk16/dark-rtl-spacious.png) |

A análise da rota pelo axe-core 4.10.3 apontou um campo numérico sem nome e duas ocorrências de aria-label em contêineres genéricos. A página passou a associar rótulos aos campos por InputId. A nova medição local no Chrome em Server não apresentou violações nem itens pendentes de revisão. Para conferir a comparação de 134 rotas com --require-clean, substituímos apenas a medição do teclado no artefato da execução 52296634000. Os dados das outras 133 rotas vieram do CI. No inventário de referência só mudou a lista de componentes cobertos pela rota, sem relaxar nenhuma regra.

A suíte Omni.Blazor.Tests em Release passou com 3.365 casos. A matriz consolidada do teclado teve 21 cenários aprovados por motor em Server (Chromium, Firefox e WebKit) e 20 por motor em WebAssembly (Chromium e Firefox), somando 103 combinações. Apenas o Server executa o cenário de reconexão do circuito. Na primeira rodada, um caso no WebKit encontrou a reabertura do painel ao renderizar o popover aninhado. Após corrigir o observador, os quatro casos de sobreposição foram repetidos nos cinco ambientes. O teste de número e máscara com as novas asserções de nome acessível também passou novamente nos cinco ambientes. Os resultados são consolidados por cenário e não representam uma execução única.

## VK17 a VK22 — integração em atendimento

O exemplo é carregado sob demanda em `/showcase/virtual-keyboard`. A ação de encerrar remove toda a árvore do atendimento. O Playground permanece pausado.

| Lote | Comportamento e regressão |
| --- | --- |
| VK17 | O DataGrid abria todos os templates editáveis no modo Cell. Agora o comando de cada célula seleciona a coluna. O teste cancela Produto, grava Lote e percorre os dois editores em Row. O exemplo mantém a cópia temporária no editor até a confirmação. |
| VK18 | O formulário rejeita o campo vazio e uma referência indisponível, limpa a mensagem ao corrigir o valor e exibe o valor aceito. O validador assíncrono é local. |
| VK19 | A troca do horário para data e intervalo confirma a hora e deixa o calendário livre. O exemplo exclui os dois calendários do escopo via `data-vk-ignore`. O teste seleciona os dias 5, 7 e 10 do mês exibido. |
| VK20 | Na rotação de 390 × 844 para 844 × 390 e de volta, o painel fixo podia cobrir o campo após a mudança de altura. O teclado acompanha o tamanho efetivo do painel enquanto aberto. O teste verifica geometria, foco e três entradas por toque. Em formulários curtos, o ajuste considera também o botão de envio, que ficava encoberto no Firefox. |
| VK21 | O teste desmonta o escopo durante a digitação sem clicar fora e verifica que uma nova sessão abre vazia. O axe inspeciona as três seções montadas. |
| VK22 | O [guia de atendimento](../virtual-keyboard.md) descreve o uso em PDV e autoatendimento, confirmação e encerramento. |

### Ensaio de descarte no Chromium

Com o host Server compilado em Release, execute em PowerShell a partir da raiz do repositório.

```powershell
$env:OMNI_BROWSER_HOST = 'server'
$env:OMNI_BROWSER_ENGINE = 'chromium'
$env:OMNI_BROWSER_CONFIGURATION = 'Release'
$env:OMNI_VK_CYCLES = '500'
try {
    dotnet test test/Omni.Blazor.BrowserTests -c Release --filter 'FullyQualifiedName~VirtualKeyboardIntegrationBrowserTests.Unmount'
    if ($LASTEXITCODE -eq 0) { Get-Content "$env:TEMP/omni-vk-metrics.json" }
} finally {
    Remove-Item Env:OMNI_VK_CYCLES
}
```

A execução normal faz dois ciclos em cada navegador. O modo prolongado usa o protocolo de depuração do Chromium para solicitar coleta antes de cada amostra. O tempo medido vai do pedido de foco até a confirmação do primeiro caractere pelo Playwright e inclui o custo de automação. A medição cobre o navegador, sem avaliar a memória gerenciada do circuito Server ou dispositivos físicos.

Resultados locais em execuções independentes. O ensaio de 500 ciclos foi iniciado antes do ajuste final para formulários curtos. A execução intermediária inclui a observação do tamanho do painel. As execuções finais incluem também a reserva de espaço e a correção de rotação no Firefox.

| Execução | Ciclos amostrados | Nós DOM | Ouvintes JS | Heap JS em bytes | Mediana / p95 |
| --- | --- | --- | --- | --- | --- |
| Inicial | 10, 50, 100 | 3735, 3957, 3735 | 86, 86, 86 | 4383180, 4694196, 4821940 | 71,8 / 110,3 ms |
| Prolongada | 10, 250, 500 | 3735, 3957, 3735 | 86, 86, 86 | 4384040, 4980044, 5025936 | 73,0 / 134,7 ms |
| Intermediária | 10, 50, 100 | 3735, 3957, 3735 | 86, 86, 86 | 4384572, 4701288, 4889104 | 85,9 / 133,5 ms |
| Final A | 10, 50, 100 | 3735, 3735, 4507 | 86, 86, 86 | 4396644, 4676904, 4925852 | 83,8 / 128,5 ms |
| Final B | 10, 50, 100 | 3735, 3735, 3735 | 86, 86, 86 | 4399752, 4669020, 4818392 | 67,1 / 120,6 ms |

Os ouvintes ficaram estáveis. A alta de 772 nós na última amostra A não se repetiu na execução B. No ensaio prolongado, a contagem de nós retornou ao valor inicial. O heap cresceu 596.004 bytes entre os ciclos 10 e 250 e 45.892 bytes entre 250 e 500. A variação merece acompanhamento. As amostras não identificam quais objetos permaneceram vivos. Houve concorrência com outras tarefas locais, portanto os tempos servem como referência exploratória.

### Regressões locais

Os seis cenários de `VirtualKeyboardIntegrationBrowserTests` passaram em Server com Chromium, Firefox e WebKit e em WebAssembly com Chromium e Firefox. São 30 combinações, com toque e rotação simulados. No Chromium Server, os 21 cenários anteriores também passaram em uma execução separada. A suíte `Omni.Blazor.Tests` passou com 3.365 testes. A verificação de formato dos arquivos C# modificados terminou com código zero e avisos de carregamento do workspace.

## VK23 a VK28 — leitura no PDV e comparação atualizada

A matriz abaixo atualiza a comparação inicial. A referência externa é o [código do RadzenVirtualKeyboard no commit 71285b2](https://github.com/radzenhq/radzen-blazor/blob/71285b2ca27f72fcd9a993793c367e5a69c39233/Radzen.Blazor/RadzenVirtualKeyboard.razor.cs). A avaliação do Radzen foi por leitura do código público. Os testes de navegador desta rodada executaram o Omni.

| Necessidade | Radzen consultado | Omni após VK27 |
| --- | --- | --- |
| Digitar em diferentes campos | O componente delimita os campos com ChildContent. | OmniVirtualKeyboardScope atende campos em seu conteúdo. OmniVirtualKeyboard também aceita vínculo direto a uma string. |
| Escolher a disposição | Há teclados alfanumérico, numérico e combinado, com layouts personalizados. | Standard, Numeric, Email, Decimal, Qwertz, Azerty, Combined, Barcode e Quantity. Layout tem precedência sobre Type. |
| Separador decimal | DecimalSeparator no componente. | Decimal e Quantity seguem a cultura. A fábrica Quantity aceita um separador explícito. |
| Acessibilidade | A API expõe nomes individuais para teclas de comando. | OmniTexts centraliza a tradução. Layouts próprios aceitam AriaLabel por tecla. Os comandos do escopo não expõem todos os mesmos parâmetros individuais. |
| Leitura no PDV | A API examinada oferece layouts genéricos e personalização. | Barcode preserva a entrada como texto e adiciona atalhos de zeros. O exemplo confirma por Enter e mantém o foco. |

A diferença mais relevante para avaliar em seguida é a personalização dos nomes acessíveis por instância quando dois teclados na mesma página usam vocabulários diferentes. Antes de criar novos parâmetros, verificar a demanda dos consumidores. A prioridade de homologação é testar o leitor e o teclado nativo nos terminais reais.

### Evidências de VK24 a VK27

Em Server com Chromium, Firefox e WebKit e em WebAssembly com Chromium e Firefox, os [quatro cenários do terminal](../../test/Omni.Blazor.BrowserTests/VirtualKeyboardTerminalBrowserTests.cs) passaram, totalizando 20 combinações.

- VK24 envia dez códigos de treze dígitos por execução, sem intervalo entre os cliques virtuais de cada código. Cada rajada termina com Enter e aguarda a confirmação antes da próxima.
- VK25 simula um leitor em modo teclado. Repete o mesmo código, inclui texto alfanumérico, ignora Enter vazio e alterna entrada física e correção virtual. O teste não mede o firmware nem o transporte do leitor.
- VK26 verifica as teclas visíveis da demonstração em 320, 390, 768 e 1024 pixels, nas densidades compacta, confortável e espaçosa. Exige pelo menos 44 × 44 pixels CSS e verifica limites horizontais e conteúdo. Essa medição é específica do terminal numérico.
- VK27 testa seleção, limite de comprimento e atalhos de dois ou três zeros no navegador. Os testes bUnit também verificam o separador decimal com mudança de cultura e o comportamento de apagar e limpar. Os catálogos foram regenerados.

### VK23 — retenção dos elementos removidos

Use o comando do ensaio prolongado acima. Com mais de dois ciclos, o teste acompanha por referências fracas o escopo do formulário, o campo e o painel. O relatório identifica grupos que sobreviveram à primeira coleta em `survivors` e à segunda coleta em `afterPaint`. Os índices começam em 1 a cada janela de amostragem. Após duas chamadas de requestAnimationFrame e uma nova coleta, o teste exige que nenhum grupo observado permaneça vivo.

Em 100 ciclos, o último grupo da janela final ainda estava vivo na coleta imediata. Após a segunda coleta não havia sobreviventes em nenhuma das três amostras, com 3.749 nós DOM e 86 ouvintes nas três. O heap JS foi de 4.428.276 a 4.842.772 bytes. A evidência é compatível com retenção temporária e não exclui retenção em outros objetos ou no circuito .NET.

| Ciclo | Grupos vivos imediatamente | Após duas atualizações e nova coleta | Nós DOM | Ouvintes | Heap JS em bytes |
| --- | --- | --- | --- | --- | --- |
| 10 | 0 | 0 | 3.749 | 86 | 4.429.828 |
| 250 | 0 | 0 | 3.749 | 86 | 5.040.676 |
| 500 | 1 | 0 | 3.749 | 86 | 5.088.784 |

A repetição de 500 ciclos em Chromium Server terminou em 2 min 27 s. A mediana do foco até a confirmação do primeiro caractere foi 67,6 ms e o p95 foi 118,1 ms. O grupo observado imediatamente no ciclo 500 correspondia ao último atendimento. O crescimento do heap nos últimos 250 ciclos foi de 48.108 bytes. Mantivemos o descarte atual e acrescentamos a regressão de retenção no modo prolongado.

A suíte local da biblioteca passou com 3.367 testes. Os 31 testes de teclado passaram em Chromium Server, incluindo os quatro novos cenários do terminal. As verificações de localização, tokens e espaços em branco passaram. O formatador emitiu um aviso de carregamento do workspace.
