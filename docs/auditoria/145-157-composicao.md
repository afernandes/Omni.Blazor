# Lotes 145 a 157 · Composição de aplicativos

## Como usar

1. Escolha uma família, um modo, uma cor de destaque e uma densidade em `/showcase/theme-picker`. Metronic é opcional e toma como referência a versão Tailwind 9.6. A proposta editável pode ser salva neste navegador.
2. Abra `/prebuilts` e escolha uma das cinco telas. Outra entrada é `/showcase/layout-builder?wireframe=responsive&prebuilt=sales`. O Builder usa o tema global. Para usar a última proposta local com contraste válido, clique em **Usar proposta local salva**. É possível voltar ao global.
3. Selecione um dos [onze wireframes](layout-builder-atlas.md), ajuste a estrutura e confira **Ver aplicativo**. Um wireframe define a estrutura inicial. Cada tela fornece o conteúdo. A troca de tela descarta o estado da demonstração.
4. **Baixar layout Razor** fornece a estrutura para um aplicativo existente. **Baixar aplicativo ZIP** aparece após escolher uma tela. Para exportar as cinco, mantenha um menu lateral, superior ou inferior ativo e marque **Incluir as cinco telas**. A tela selecionada ocupa a rota raiz.
5. Extraia o ZIP em uma pasta própria. Com o SDK .NET 10, defina a variável de ambiente `OmniBlazorProject` com o caminho absoluto de `src/Omni.Blazor/Omni.Blazor.csproj` desta revisão e execute `dotnet run`. O ZIP não contém binários da biblioteca. A alternativa `OmniVersion` requer um pacote publicado compatível. Use um perfil de navegador limpo para conferir o tema inicial, pois preferências prévias têm precedência.

## Escopo e regressões

| Lote | Alteração | Evidência automatizada |
|---|---|---|
| 145 | Sementes independentes de sucesso, informação, alerta e erro. Derivação de texto em OKLCH e verificação de contraste de pelo menos 4,5 para 1 sobre a superfície da proposta. JSON v1 continua aceito, v2 carrega as quatro cores. | ThemeDefinitionTests e edição, histórico, restauração e JSON no Studio |
| 146 | Preset Metronic aplicado a cards, tabelas, campos desativados e badges | Troca de preset e restauração dos estilos calculados |
| 147 | Tempos compartilhados para pressão, entrada, painel e layout | Duração sobrescrita e redução de movimento |
| 148 | Onze pontos de partida por query e seletor | Estrutura, menu persistente, quiosque e código Razor |
| 149 | Navegação responsiva, híbrida, superior e inferior. Painel auxiliar recolhível | Mudança para viewport móvel, troca de seção e independência entre menu inferior e rodapé |
| 150 | Fontes de 26 páginas do Omni.Templates e links para quatro exemplos da Forneria | Contagem, busca e abertura do código de login |
| 151 | Acesso simulado, perfil e saída | Código inválido, edição e descarte do código de teste |
| 152 | Filtro, alteração de papel, suspensão e reativação | Proteção ao último administrador ativo |
| 153 | Painel de pedidos, média, meta e gráfico com valores textuais | 7 e 14 dias, 220 e 430 pedidos |
| 154 | Reposição, venda, histórico e próximo contato por cliente | Bloqueio por saldo insuficiente, baixa, total decimal e isolamento dos históricos |
| 155 | Agenda semanal, criação, conclusão e adiamento | Mudança de data, contagem e reabertura |
| 156 | Projeto Blazor Server com uma ou cinco telas, layout, tema e fontes | Conteúdo dos ZIPs, rotas, retorno ao tema global e exclusão de telas não escolhidas |
| 157 | Verificação integrada | axe nas cinco telas, teclado, largura a 390 px e execução do projeto exportado |

## Limites de uso

As cinco telas usam dados fictícios em memória. O código de teste está visível. Autenticação, autorização, persistência, integrações financeiras e operações reais de estoque dependem do sistema consumidor. Os 26 exemplos de código dependem de Omni.Templates. Os quatro exemplos externos à composição usam os layouts da Forneria. O ZIP inclui apenas os componentes próprios selecionados. Não há arquivos comerciais do Metronic.

As análises de contraste cobrem os pares calculados e as regiões que foram exercitadas. A navegação por teclado automatizada verifica o retorno ao primeiro controle. Uma revisão com tecnologias assistivas, zoom, temas de terceiros e fluxos reais permanece necessária. O Playground continua pausado.

## Execução local em 15/12/2026

- Biblioteca em Release com 2.837 aprovações e gerador de manifesto com 64. O manifesto foi regenerado para os cinco tokens de movimento.
- O filtro de navegador abrange ThemeStudioBrowserTests, ThemeTokenBrowserTests, Theme_SaveLoad e Studio_AdvancedTokens. A matriz de WebAssembly com base `/Omni.Blazor/` passou em Chromium, WebKit e Firefox com 38 casos por navegador. Após o ajuste da largura dos links, das categorias e da sincronização do foco, uma nova publicação passou nos cinco cenários diretamente afetados em cada um dos três navegadores. O SDK indicou ausência do workload opcional wasm-tools. Não houve medição de AOT local.
- A edição de cores é verificada por evento change no seletor nativo. O teste de usuários aguarda a filtragem antes de alterar a permissão. A troca de tela aguarda o novo título e o fechamento do editor antes de verificar o foco.
- Na revisão visual do modo híbrido a 1440 px, os botões de texto herdavam a largura de 40 px do botão de menu. O seletor passou a atingir somente o botão direto do cabeçalho. Os cinco rótulos passaram a caber em uma linha. Em telas estreitas, a faixa permite rolagem horizontal interna. A verificação de largura cobre também a prévia a 390 px.
- Chromium, Server Release e cinco telas, com outras suítes locais em execução. Do clique até salvar o ZIP no disco em cinco repetições foram medidos 482, 202, 192, 228 e 209 ms. Mediana de 209 ms, arquivo de 11.256 bytes. Não existia exportação ZIP em 140–144 para comparação. Trata-se de uma referência local, sem meta de produção.
- Aplicativo extraído em diretório separado e compilado com referência ao projeto local. A execução confirmou carregamento dos estilos isolados, troca de período, navegação pelas cinco rotas e inclusão de tarefa. A medição não cobre uso com uma versão publicada do pacote.
- Server Release passou nos 38 cenários em cada navegador (Chromium, WebKit e Firefox). As execuções em que o CSS foi recompilado durante uma sessão ativa apresentaram cores padrão do navegador. A rodada final utilizou uma compilação estável. Evite modificar o bundle enquanto o host estiver em teste.
- A verificação de espaços em branco dos arquivos C# modificados terminou com código zero e aviso ao carregar o workspace. O build final do host e das suítes de navegador não registrou avisos ou erros.

## Revisão de uso da biblioteca

A revisão comparou os arquivos Razor das telas com a revisão 4580ed2. A contagem é de declarações no código-fonte. Um componente pode aparecer várias vezes quando uma tela é renderizada.

| Controle anterior | Quantidade | Componente usado |
|---|---:|---|
| select | 18 | OmniSelect, incluindo os quatro seletores do Layout Builder |
| button | 58 | OmniButton |
| input | 53 | OmniCheckBox, OmniTextBox, OmniNumeric, OmniDatePicker, OmniSlider e OmniColorPicker |
| textarea | 6 | OmniTextArea |
| progress e meter | 2 | OmniProgress |

O Builder também usa OmniCard, OmniProgressCircular e OmniSparkline. As cinco telas do ZIP compartilham um OmniCard. O seletor de famílias dentro do próprio OmniThemePicker usa OmniSelect e mantém os títulos localizados. O editor hexadecimal mantém um rascunho até a saída do campo. O aplicativo exportado continua usando os componentes da biblioteca.

O teste ShowcaseCompositionTests verifica o código do editor, do catálogo, das telas de composição e dos wireframes. Os testes de navegador exercitam a lista de opções, a seleção pelo teclado, os campos da prévia e a presença de componentes nos fontes do ZIP. Os diálogos do calendário e do seletor de cores possuem identificação acessível.

Continuam em HTML os elementos de estrutura e conteúdo, incluindo links, títulos, grupos de campos e seções expansíveis. Elementos nativos renderizados internamente pelos próprios componentes fazem parte de sua implementação. As 26 páginas de referência de Omni.Templates e os quatro aplicativos externos à composição não foram migrados nesta revisão.
