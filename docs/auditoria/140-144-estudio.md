# Lotes 140 a 144 · Theme Studio e aplicação de referência

O Playground continua pausado. O estúdio está em `/showcase/theme-picker`. O [Layout Builder](layout-builder-atlas.md) tem uma rota própria em `/showcase/layout-builder`.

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
