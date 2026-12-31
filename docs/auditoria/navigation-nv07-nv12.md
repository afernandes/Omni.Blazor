# Navegação NV07 a NV12

## Uso e limites

As opções novas são explícitas. O Playground continua pausado. O exemplo de orçamento mantém a observação somente na instância da página. A recuperação de rascunhos continua opcional.

| Lote | Componente | Comportamento e regressão |
| --- | --- | --- |
| NV07 | OmniTabs e OmniTabItem | `Closable` habilita o controle visual e Delete. `CanCloseAsync` pode vetar. Uma tentativa pendente bloqueia duplicatas e recebe cancelamento se o item sair ou o componente for descartado. O exemplo mantém o texto após veto e fecha após salvar. |
| NV08 | OmniTabs | `Reorderable` permite arrastar ou usar Ctrl + Shift + seta na direção visual. `Pinned` reserva as primeiras posições e impede mover ou fechar. Os painéis usam a identidade da aba. O teste verifica a seleção após mover e o limite das fixadas. |
| NV09 | OmniPanelMenu | `Filter` compara rótulos sem distinguir caixa e acentos. `AutoExpandActivePath` descobre a rota nos ramos fechados. A busca é temporária. `ExpansionKey` grava apenas a expansão manual. Há testes de busca em vários níveis, mudança de rota, recarga e leitura tardia. |
| NV10 | OmniDrawer | `Resizable` habilita o separador no modo aberto de desktop. Setas ajustam 10 px, Shift reduz o passo para 1 px, Home e End aplicam os limites. Escape cancela o arraste. `WidthPersistKey` é independente de `Persist`. O teste cobre recarga, limites, modo sobreposto e preferência atrasada. |
| NV11 | OmniStepper | `Error` associa o erro à etapa. `SkipText` habilita a ação de pular uma etapa opcional com destino disponível. A ação passa por `CanChangeAsync` e só então dispara `OnSkipped`. `Actions` substitui o rodapé e recebe o componente com as ações e o estado de validação. |
| NV12 | Showcase | Fila de atendimento, pesquisa de operações, variantes do Drawer e revisão opcional usam componentes Omni.Blazor. A demonstração de menu recolhido deixa de anunciar uma região complementar dentro da região principal. |

### Integração

- Para abas dinâmicas, use `@key` com identidade estável, remova o registro em `OnClosed` e espelhe a ordem em `OnReordered` se o aplicativo precisar reconstruir a lista. Os índices são os da ordem exibida. O fechamento nativo remove o painel. Para reabrir uma declaração fixa fechada, recrie a declaração com uma nova chave.
- O veto de fechamento protege a operação de fechar a aba no componente. O aplicativo continua responsável por salvar dados e tratar saídas da página.
- Filtrar ou descobrir a rota ativa monta também os descendentes de ramos fechados. Em árvores grandes, considere o custo dos componentes filhos. O modo padrão continua desmontando os ramos fechados.
- Use chaves distintas e estáveis para preferências locais de largura e expansão. Não inclua dados sensíveis nas chaves. A largura escolhida no desktop permanece separada do estado de abertura no celular.
- Validar a conclusão e salvar os dados continua sendo responsabilidade de `OnComplete`. O estado de etapa pulada é distinto do estado de etapa concluída.

## Método de verificação

A base funcional foi a publicação local NV06 de `17da22c6`. Depois dessa captura, o PR #217 recebeu ajustes no contorno de foco e nas referências visuais, até `9f424d30`, além do ajuste de contraste em `6591ecfb`. A comparação binária usa a DLL original de NV06. Os testes de navegador de NV12 já incluem o ajuste de foco.

O script [measure_navigation_workspace.py](../../scripts/measure_navigation_workspace.py) recebe dois diretórios publicados e preparados sob `/Omni.Blazor`, o arquivo local do axe-core e o caminho de saída. Ele compara os mesmos fluxos padrão nas duas versões e testa a identidade do campo na fila nova. Para reproduzir com Playwright Python e Chromium instalados, execute na raiz do repositório.

```powershell
python -B scripts/measure_navigation_workspace.py $nv06 $nv12 $axe docs/auditoria/navigation-nv12.json
python -B scripts/measure_navigation_workspace.py $nv06 $nv12 $axe docs/auditoria/navigation-nv12-keyboard.json --keyboard-only
```

O teste de memória registra referências fracas aos elementos removidos e solicita coleta via CDP após o aquecimento, na metade e ao concluir 200 ciclos por fluxo e versão. Os contadores de DOM e JavaScript não medem o heap gerenciado do .NET. A fila com preservação de estado tem um teste separado de identidade do campo ao mover e de remoção do DOM após salvar.

A [execução inicial](navigation-nv12-loaded.json), anterior aos ajustes finais da alça e do contraste, em paralelo com a matriz de navegadores registrou medianas de 6,35 ms em NV06 e 7,20 ms em NV12 por 50 setas. A medição dedicada alterna as versões e a ordem de abertura das páginas em cinco rodadas com dez pares por rodada. Trata-se de eventos sintéticos de foco local em uma barra RTL de 180 px, sem comunicação com o servidor.

## Correções verificadas

- A regressão visual do PR #217 mostrou o contorno da primeira aba cortado pelo contêiner de rolagem. O contorno agora fica dentro da aba. As três referências foram revisadas com o mesmo perfil de movimento reduzido da automação. O limite de comparação permaneceu em 0,5%.
- O axe encontrou um `aside` de demonstração aninhado em `main` no PanelMenu. Somente esse contêiner de exemplo recebeu `role="presentation"`. A navegação interna mantém sua semântica.
- No WebKit com Server, uma execução do teste ampliado manteve a largura inicial de 232 px ao pressionar Home, que deveria aplicar 180 px. A alça agora fica oculta até o registro dos controles no navegador. O teste verifica a disponibilidade, a largura inicial restaurada, a prévia, o cancelamento com Escape, o arraste confirmado e a ida e volta pelo layout móvel.
- O controle numérico da etapa ativa no Showcase apresentou razão de contraste de 3,186 para 1 no tema claro em repouso, hover, foco e ativação. Isso ficou abaixo do mínimo de 4,5 para 1. A borda continua usando a cor de destaque e o número usa `--omni-fg`. O próprio script de auditoria do CI reproduziu o problema com a folha anterior e aprovou a nova.

## Resultados locais

A publicação final inclui o ajuste de contraste do PR #217 e os commits de código `3df041e3` e `82e2717a`. Os [dados por fluxo](navigation-nv12.json) e [tempos de teclado](navigation-nv12-keyboard.json) foram coletados novamente após concluir a matriz.

| Medida | NV06 inicial | NV12 final |
| --- | ---: | ---: |
| Mediana dedicada por 50 setas, 50 amostras por versão | 4,05 ms | 4,05 ms |
| Mediana por 50 setas na execução geral, 10 amostras | 4,10 ms | 4,05 ms |
| Grupos de menu removidos ainda vivos após 200 ciclos | 0 | 0 |
| Conteúdos de abas removidos ainda vivos após 200 ciclos | 0 | 0 |
| Variação de nós DOM e ouvintes JS por fluxo padrão | 0 e 0 | 0 e 0 |
| Variação de heap JS no menu | +575.848 bytes | +573.808 bytes |
| Variação de heap JS nas abas | +604.392 bytes | +567.000 bytes |
| Violações axe-core 4.10.3 nas quatro páginas em 1366 × 850 | 1 | 0 |
| Estados com falha de contraste do Stepper, dois temas e quatro estados | 4 de 8 | 0 de 8 |

As medianas dedicadas coincidiram. Os valores individuais variaram entre rodadas. Os deltas de heap positivos incluem o runtime e outras alocações da página. Não permitem concluir que houve ganho de memória ou ausência de vazamentos em outros fluxos.

A amostra nova apresentou dois controles de fechamento, duas abas móveis, uma aba fixada, filtro e caminho ativo, um separador de largura e uma ação de pular. A fila preservou o mesmo nó de entrada e o valor em 200 movimentações, manteve a edição após o veto e retirou o campo do DOM após salvar e fechar. Esses recursos foram medidos somente nas páginas que os habilitam.

### Validação

- A suíte `Omni.Blazor.Tests` passou com 3.594 testes, sem falhas nem dispensas. O ApiCompat não identificou quebra binária em relação à DLL NV06. Os catálogos foram regenerados. A verificação de formatação retornou zero, com um aviso de carregamento da solução. As verificações de segurança assíncrona, tokens e textos localizáveis passaram.
- A matriz final passou com 88 testes por combinação, 440 no total, sem falhas nem dispensas. Foram usados Server com Chromium, Firefox e WebKit e WebAssembly com Chromium e Firefox. O teste de largura também passou em três repetições específicas no WebKit após a correção.
- O WebAssembly local foi publicado sem as otimizações opcionais de `wasm-tools`. Os testes usaram navegadores automatizados com tamanhos de tela simulados. A avaliação com leitores de tela e dispositivos físicos permanece pendente.
- O CI do PR #217 cobre NV01 a NV06. As evidências de NV07 a NV12 são locais.
