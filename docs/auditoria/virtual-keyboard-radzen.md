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
