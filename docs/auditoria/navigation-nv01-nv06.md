# Navegação NV01 a NV06

Referência em `cbbf3693` (OV42). O Playground permaneceu pausado. As páginas de Tabs e Stepper usam os controles do Omni.Blazor no Showcase. A retenção de abas é opcional e não grava formulários em disco.

## Comparação funcional

Foram consultados os fontes locais do Radzen.Blazor em `b400e7bd4` e a distribuição HTML Tailwind do Metronic 9.6.0. A análise das referências foi estática. Os resultados de navegador desta auditoria medem o Omni.Blazor.

| Área | Referência observada | Decisão no Omni.Blazor |
| --- | --- | --- |
| Drawer | `RadzenSidebar.razor.cs` vincula o modo responsivo ao layout. Em `dist/html/demo1/index.html` do Metronic, a barra lateral fixa alterna para drawer conforme a largura. | Usar as variantes existentes. Ao trocar de perfil, ler a nova chave de preferência. Ignorar valores inválidos e respostas atrasadas depois da intervenção do usuário. |
| Menu | `RadzenPanelMenu.razor.cs` trata setas de expansão e retorno. `src/core/components/menu/menu.ts` do Metronic separa acordeão e menu flutuante. | Navegar na lista em linha com setas, Home e End, invertendo as setas horizontais em RTL. Manter o mecanismo próprio dos menus flutuantes. Expor expansão e bloqueio do comando. |
| Abas | `RadzenTabs.razor.cs` oferece modos de renderização. Os botões de notificações do Metronic apontam para painéis pelo atributo `data-kt-tab-toggle`. | `KeepAlive` permite manter os painéis montados. A remoção da aba ativa prefere a próxima e usa a anterior quando necessário. O exemplo controla abertura e fechamento na coleção do aplicativo. |
| Rotas | `RadzenBreadCrumbItem.razor` expõe a página atual e o PanelMenu possui modos de correspondência. | Conservar a trilha fornecida pela aplicação, com um único `aria-current="page"` no último item. Tratar a raiz como rota exata. Links externos não são ativados por coincidência do caminho. |
| Etapas | `RadzenSteps.razor.cs` valida a mudança por `CanChange` antes da seleção. | `CanChangeAsync` recebe índices de origem e destino e um token. Bloquear comandos em paralelo, cancelar validação obsoleta e liberar a navegação ao concluir. |

Não foi introduzido um segundo componente Wizard. O Stepper continua sendo o componente para fluxos em etapas. A validação antes de mudar de etapa é independente da ação final `OnComplete`. Regras de autorização e de integridade de dados continuam a cargo do aplicativo.

## Compatibilidade e uso

- `OmniTabs.KeepAlive` é falso por padrão. Quando ativado, todos os painéis são montados, inclusive os inativos. Isso preserva o estado local, mas mantém recursos dos filhos e suas validações enquanto estiverem montados. Remover a aba ou desmontar a página continua descartando os filhos.
- `OmniStepper.CanChangeAsync` é opcional. Retornar falso preserva a etapa. O exemplo permite voltar sem bloquear, valida o campo de referência ao avançar e usa uma espera cancelável para simular a consulta. Uma alteração do índice pelo pai não dispara uma validação recursiva.
- A decisão de guardar a abertura do drawer continua dependendo de `Persist`. Essa preferência visual não habilita recuperação de rascunhos.

## Evidências antes e depois

Sete testes novos falharam contra a referência, entre 76 testes do recorte inicial. Após a implementação, os testes passaram. Coberturas adicionais exercitam desativação do KeepAlive, corrida entre armazenamento e ação manual, cancelamento, conclusão pendente, navegação pelo histórico, teclado e larguras móveis.

| Cenário | OV42 | NV06 |
| --- | --- | --- |
| Preferência do Drawer, chave A fechada e B aberta | Mantém o estado de A | Lê uma vez por chave e abre B |
| Preferência de abertura corrompida | Interpreta como fechado | Preserva o estado informado |
| Ramo controlado e desativado | Sem estado de expansão acessível | Expansão reflete o parâmetro e o botão fica desativado |
| Remover B em A, B, C com B ativa | Seleciona A | Seleciona C |
| Página raiz no próprio endereço | Sem destaque | Marcada como atual |
| Leituras de uma sequência de 100 itens no breadcrumb | 10.100 | 100 |
| Conclusão sem etapas | Habilitada | Desativada |

## Showcase WebAssembly

O [arquivo de resultados](navigation-nv06.json) contém as amostras de Chromium 160.0.8195.19. Foram usadas duas publicações com a mesma base `/Omni.Blazor`, viewport de 1366 × 850, idioma pt-BR e movimento reduzido. Para reproduzir, prepare os dois diretórios wwwroot com `scripts/prepare_github_pages.py` e execute `python -B scripts/measure_navigation.py <wwwroot-ov42> <wwwroot-nv06> docs/auditoria/navigation-nv06.json --cycles 200` com Playwright e Chromium disponíveis.

| Medida | OV42 | NV06 |
| --- | ---: | ---: |
| Expandiu Cadastros com seta para a direita | Não | Sim |
| Índice após seta à esquerda partindo da primeira aba em RTL | 3 | 1 |
| Conteúdo de 449 px em barra de 180 px | Transborda | Rolagem interna |
| Mediana de 50 deslocamentos de foco nas abas | 5,0 ms | 4,6 ms |
| Elementos marcados como página atual no primeiro breadcrumb | 0 | 1 |
| Separadores ocultos da árvore de acessibilidade | 0 | 2 |
| Crescimento do heap JS no menu em bytes | 608.984 | 574.540 |
| Crescimento do heap JS nas abas em bytes | 573.784 | 604.096 |

A mediana de teclado foi 8% menor em dez pares alternados após aquecimento. Os tempos variaram e medem eventos sintéticos locais com mudança de foco, sem garantir a mesma diferença em outras máquinas. O primeiro protótipo relia a geometria a cada seta. A versão final usa o foco nativo ao navegar e ajusta a rolagem para seleção programática e redimensionamento. Em uma barra RTL estreita, a primeira implementação deixou a nova aba totalmente fora da área visível. A regressão exige visibilidade de pelo menos 95%.

Foram 200 ciclos de expansão e recolhimento e 200 de alternância de abas por versão. A medição de descarte das abas usa o comportamento padrão, sem KeepAlive. Nos marcos de 100 e 200 ciclos, nenhuma referência fraca permaneceu viva após a coleta. A diferença final de nós DOM e listeners foi zero em todos os perfis. O crescimento de heap inclui a instrumentação. O valor maior das abas em NV06 merece acompanhamento, sem evidência de acumulação dos elementos rastreados. O ensaio não mede o heap .NET nem exclui retenção em sessões mais longas.

## Validação final

- APICompat contra a DLL de OV42 concluiu sem incompatibilidades. Manifesto regenerado para as duas adições opcionais.
- 3.584 testes .NET aprovados. Verificações de segurança assíncrona, tokens e localização passaram. A formatação retornou zero com aviso no carregamento do workspace.
- Na primeira matriz, Escape logo após abrir o drawer falhou no WebKit e Firefox com Server. Antes do registro da camada modal, a ação do backdrop agora é usada se não houver outra camada responsável. O teste de fechamento antecipado falhou na versão anterior. A correção passou em três repetições dos dois cenários por navegador, 12 execuções adicionais.
- Na matriz final de regressão, 83 testes por combinação em Server com Chromium, WebKit e Firefox e WebAssembly com Chromium e Firefox. Foram 415 resultados aprovados sem falhas nem dispensas. O recorte inclui controles fundamentais, foco, menus, overlays e navegação.
- A publicação WebAssembly local não usou as otimizações opcionais de wasm-tools. Viewports móveis foram simulados. A homologação em aparelhos físicos e com leitores de tela permanece pendente. O CI do PR #216 cobre OV37 a OV42.
