# Lotes 140 a 144 · Theme Studio e aplicação de referência

O Playground continua pausado. O estúdio está em `/showcase/theme-picker`. O [Layout Builder](layout-builder-atlas.md) tem uma rota própria em `/showcase/layout-builder`.

## Revisão de responsabilidades

A [revisão do Theme Studio e do Layout Builder](layout-builder-atlas.md) substitui as escolhas visuais locais do construtor por herança do tema da aplicação. Metronic 9.6 é uma família opcional. A rodada abaixo registra o estado anterior à revisão.

## Fluxos entregues

| Lote | Uso | Regressão principal |
|---|---|---|
| 140 | O inspetor agrupa cor, tipografia, forma e efeitos. Valores exatos, restauração por campo, versões anterior e posterior e estado de gravação ficam disponíveis no editor. A importação fica em Código e importação. | `Edit_ExactColorAndReset_RestoresPreviousValue`, importação legada, contraste e paridade entre CSS e proposta |
| 141 | Em Cenário, escolha Aplicativo interativo. A janela de 360, 768 ou 1280 px tem grade ordenável, menu, formulário e caixa simulado com confirmação. O ambiente claro/escuro altera o entorno e o esquema de controles nativos. As cores editadas continuam explícitas. | `Preview_DeviceSwitchAndCheckout_UsesIndependentViewport` mede a largura interna de 360 e 768 px, validação, inclusão de item e diálogo |
| 142 | O seletor oferece Grafite, Farol e Jade, além das três famílias anteriores. | `SetPresetAsync_SwitchThenReload_PreservesModeDensityAndIndependentAccent` e `Preset_SelectAndReload_UsesCorrespondingSurfaces` |
| 143 | Galeria com até oito propostas, cada uma com até cinco versões. Duplicar cria um tema a partir da versão mais nova. A exclusão exige confirmação. | `Gallery_DuplicateReloadRestoreAndDelete_PreservesOriginal` |
| 144 | Alternância Editar e Visualizar em painéis estreitos, foco por teclado, contraste e movimento reduzido. | `Studio_KeyboardReducedMotionAndNarrowLayout_RemainsAccessible` e verificações do seletor |

A comparação simples acompanha as edições. A prévia do aplicativo inicia outra instância Blazor em iframe. Use **Atualizar proposta** depois de editar para aplicar a nova definição e reiniciar a amostra. A troca de largura preserva o documento. Em telas menores que o dispositivo, a área de simulação tem rolagem própria. A proposta contém somente os tokens validados de `ThemeDefinition` na URL. Não coloque dados de negócio nessa rota.

## Escolha de família

- Grafite usa raio de 4 px e destaque índigo. Reduz o espaçamento vertical da grade na densidade padrão.
- Farol usa limites bem marcados e dispensa a sombra principal. O botão azul padrão sobre branco tem razão de contraste de 10,86∶1 no modo claro.
- Jade usa raio de 16 px, verde e maior espaçamento de botões e campos na densidade padrão.

As densidades compacta e espaçosa explícitas têm precedência sobre os ajustes de família. As famílias definem tokens globais da biblioteca. As propostas da galeria são definições locais exportáveis com um escopo de CSS. A galeria não grava preferências do seletor global.

## Persistência e limites

O histórico de edição é limitado a 20 entradas em memória. O salvamento rápido usa a chave existente e os perfis de organização e usuário continuam sendo exemplos locais. A galeria usa `themes.gallery.v1` via `IWorkspacePresetStore`. O adaptador do navegador acrescenta o prefixo `omni.preferences.v1.`. A leitura valida cada revisão e interrompe gravações se detectar conteúdo inválido. Antes de salvar, compara o conteúdo atual com o último carregado. Duas gravações rigorosamente simultâneas ainda exigem controle de concorrência no armazenamento.

## Homologação

O relatório de axe cobre a área aberta do editor e o estado inicial do construtor. Teclado, foco, tamanhos, diálogos e preferências foram exercitados em cenários automatizados. A validação ainda requer leitores de tela com usuários, dispositivos físicos e uma revisão das combinações de componentes não exercitadas. A aplicação de exemplo usa dados simulados.

A suíte de regressão de navegador está em [ThemeStudioBrowserTests](../../test/Omni.Blazor.BrowserTests/ThemeStudioBrowserTests.cs), [ThemeTokenBrowserTests](../../test/Omni.Blazor.BrowserTests/ThemeTokenBrowserTests.cs), [BusinessEvolutionBrowserTests](../../test/Omni.Blazor.BrowserTests/BusinessEvolutionBrowserTests.cs) e [ShowcaseEvolutionBrowserTests](../../test/Omni.Blazor.BrowserTests/ShowcaseEvolutionBrowserTests.cs).

## Resultados da rodada local

- Blazor Server e projeto de testes de navegador compilados em Release com zero erros e zero avisos na rodada final.
- Biblioteca com 2.834 testes aprovados, incluindo descarte de OmniDrawer com circuito desconectado. Manifesto com 64 aprovados. O verificador de literais de localização passou. O verificador de formatação dos arquivos C# alterados retornou 0, com aviso de carregamento do workspace.
- AtlasLayout.razor baixado pelo navegador compilou em um projeto Razor .NET 10 separado com referência à DLL local, sem erros nem avisos. Isso verifica o contrato de compilação. A integração com rotas, autorização e conteúdo de um aplicativo consumidor continua a cargo do projeto que o adotar.
- WebAssembly publicado em Release, com trimming e preparação de GitHub Pages em /Omni.Blazor. O SDK informou ausência da otimização opcional wasm-tools. A medição de tamanho otimizado fica fora deste ensaio.

| Host | Chromium | WebKit | Firefox |
|---|---|---|---|
| Server | 21/21 | 20/21, depois 21/21 | 21/21 |
| WebAssembly | 21/21 | 21/21 | 21/21 |

São 126 execuções na matriz de 21 casos, com repetições entre hosts. A revisão final do teste de prévia foi exercitada separadamente nas demais combinações. Os quatro ensaios de tokens executam em páginas de CSS isoladas.

Na primeira rodada de 20 casos em WebAssembly, Chromium e WebKit mediram o editor antes de a navegação lateral liberar a coluna. Uma reprodução no Chromium com viewport de 360 px observou 19 px durante a troca e 292 px após a atualização, com conteúdo e área útil da mesma largura. O teste espera o espaço de edição antes de continuar. No WebKit Server, o botão Revisar apareceu antes de a interação responder em uma execução. A regressão passou a aguardar a inicialização da navegação no iframe. A repetição inclui a mesma validação do campo obrigatório. Não foram aumentados os limites globais.

Na inspeção do construtor foram corrigidos o contraste do cartão de destaque, o nome acessível da marca, a largura recolhida da variante Mini e o descarte do menu após perda do circuito. As regressões verificam cor de referência com aviso, retorno ao padrão, perfil de 280 e 80 px, modo escuro, RTL, rodapé, download Razor, largura móvel e transição de 300 ms.
