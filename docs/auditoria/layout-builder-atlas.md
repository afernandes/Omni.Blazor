# Layout Builder e tema Atlas

Abra `/showcase/layout-builder` pelo link no [Theme Studio](140-144-estudio.md). O aplicativo da demonstração é a própria prévia. Use **Ver aplicativo** para ocultar a configuração, navegue pelos exemplos e retorne pelo botão **Layout Builder**. Para reaproveitar a estrutura, escolha **Baixar layout Razor**. O arquivo contém um layout interativo com `@Body`, menu e cabeçalho. As métricas de exemplo e o editor ficam fora da exportação.

## Integração

1. Use a versão de Omni.Blazor que contém `Themes/_atlas.scss` com interatividade Blazor, `AddOmniComponents()` e `OmniTheme`. O CSS da família está no bundle da biblioteca.
2. Coloque `AtlasLayout.razor` na pasta de layouts, importe o namespace correspondente e use `@layout AtlasLayout` na página de destino. É possível também configurar o layout padrão no roteador.
3. Substitua a navegação de amostra por links da aplicação. Se precisar da fonte Inter, configure-a no aplicativo. A pilha de fontes prevê Helvetica, Arial e a fonte sem serifa do sistema.
4. O tema vale somente dentro de `.omni-layout.omni-atlas`. Um overlay renderizado fora da árvore não herda esse escopo. Defina o local do host de overlays conforme o aplicativo e teste o contraste com o conteúdo real.

## O que foi medido

Comparação em Chromium com área de 1440 × 940. Foram inspecionados a [Demo 1 do Metronic 8](https://preview.keenthemes.com/metronic8/demo1/), seu [Layout Builder](https://preview.keenthemes.com/metronic8/demo1/?page=layout-builder) e a Demo 1 HTML fornecida do Metronic Tailwind 9.6.0. Para esta última, os recursos externos foram bloqueados. A fonte de sistema observada depende desse ambiente.

| Aspecto | Bootstrap 8 | Tailwind 9.6 local | Atlas |
|---|---|---|---|
| Barra lateral aberta | 265 px, escura | 280 px, clara | 265 ou 280 px, cor independente |
| Recolhimento | 265 para 75 px em 300 ms | 280 para 80 px em 300 ms | 265 para 75 ou 280 para 80 px em 300 ms |
| Cabeçalho | 74 px | 70 px | mínimo de 74 ou 70 px, quebra para telas estreitas |
| Cartão | raio 8,125 px, sombra 0 3px 4px a 3% | raio 12 px, sombra 0 1px 2px a 5% | raio 8 ou 12 px e sombras correspondentes |
| Ação primária | transição de cor, fundo, borda e sombra em 150 ms | cor e sombra em 150 ms | fundo em 150 ms com curva por perfil |
| Botão com texto branco | #1B84FF, 3,63∶1 | azul da paleta Tailwind | #0865CC, 5,61∶1 por padrão. Azul de referência opcional com aviso |

No pacote local, `metronic-tailwind-html-demos/src/css/demos/demo1.css` declara dimensões e sincroniza largura, recuo e posição lógica do cabeçalho. `src/css/config.ktui.css` separa superfície, texto e ação principal. O teste com o controle da página `dist/html/demo1/index.html` confirmou a passagem para 80 px. Na v8, a transição de largura é acompanhada pelas margens do conteúdo em 300 ms e pela cor dos links em 200 ms. Em Atlas, a grade existente acompanha a largura do drawer. As regras globais de movimento reduzido continuam valendo. A classe de recolhimento é importante porque o drawer Mini permanece aberto enquanto exibe ícones.

O Layout Builder v8 agrupa opções gerais, estruturas, barra lateral, cabeçalho, barra de ferramentas, painel auxiliar e rodapé. Atlas implementa a primeira seleção de opções, com direção RTL, largura fluida ou limitada, menu, cabeçalho fixo, ações, rodapé e restauração. O modo escuro e o menu claro são independentes. A amostra reutiliza OmniLayout, OmniDrawer, OmniMain e OmniIcon. O arquivo exportado também usa OmniDrawerToggle.

## Ensaio de movimento

Em Chromium headless, com janela de 1440 × 940, foram acionados três ciclos de mudança por página, na sequência recolher, expandir, recolher. Cada amostra mede os eventos de início e fim da transição de largura e os intervalos entre callbacks de requestAnimationFrame dentro dessa janela. O tempo entre o clique e o primeiro evento não entra nessa medição.

| Página | Larguras em px | Duração CSS informada pelo evento | Intervalo observado entre eventos | Maior intervalo entre callbacks |
|---|---|---|---|---|
| Atlas em Blazor Server local | 265 ↔ 75 | 300 ms | 284 a 299 ms | 17 ms |
| Demo 1 Tailwind local | 280 ↔ 80 | 300 ms | 300 a 320 ms | 17 ms |
| Demo 1 Bootstrap pública | 265 ↔ 75 | 300 ms | 325 a 346 ms | 83 ms |

O número de callbacks por transição variou de 17 a 18 no Atlas, de 19 a 20 na v9 e de 8 a 9 na v8. O ensaio é exploratório. As páginas têm conteúdos, gráficos, scripts e origens diferentes. Havia outros testes em execução. Não usar as diferenças como ranking de desempenho nem como orçamento de produção. A próxima medição deve fixar carga, quantidade de linhas e hardware, além de incluir o tempo do clique à primeira resposta em rede real.

## Limite de fidelidade e próximos passos

A equivalência visual exata depende da versão, tipografia instalada, conjunto de ícones, ilustrações, componentes, conteúdo e estados. O código é próprio. O pacote comercial, suas fontes, ilustrações e scripts não foram incorporados. O arquivo LICENSE-REMINDER.txt do pacote sinaliza condições de uso por projeto. Para um aplicativo que precise reutilizar os materiais originais, conferir as condições específicas antes da integração.

Prioridade sugerida para evoluir a partir do shell e dos diretórios locais de conceitos React, das páginas HTML e dos aplicativos da v8:

1. **Layout e efeitos**. Presets de navegação horizontal, painel auxiliar, menu móvel expandido e cabeçalho com elevação ao rolar. Para painéis temporários, priorizar transform e opacidade. Medir no navegador o custo de layout da animação de largura na presença de DataGrid. Validar teclado, Escape, foco, RTL e movimento reduzido.
2. **Páginas essenciais**. Autenticação, perfil, conta, permissões, listagem e detalhe com estados vazio, carregando e erro. Incluir comparação visual por rota nos dois modos.
3. **Aplicativos de referência**. Começar por estoque e CRM, aproveitando DataGrid, formulários e validações. Seguir com calendário e tarefas. Depois considerar correio, imobiliário e IA, que precisam de integrações próprias. Painel, Vendas e Clientes atuais são variações da amostra com números simulados.
4. **Paridade controlada**. Fixar uma versão de referência por aplicativo, comparar capturas nas mesmas dimensões e fontes e validar os estados de foco, hover, seleção, menu e diálogo. Medir duração efetiva e quadros perdidos. As durações declaradas em CSS não comprovam fluidez.
