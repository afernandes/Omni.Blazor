# Aceite do showcase WASM — 27 de novembro de 2026

A publicação Release foi servida localmente sob `/Omni.Blazor/`. As 217 rotas por componente foram comparadas com o catálogo embarcado na publicação. Cada linha identifica o alvo que ficou visível depois da preparação. Na coluna de estados constam valores encontrados na superfície ou em seus descendentes. Para filhos declarativos, a evidência visual pertence ao consumidor. A matriz de novembro contém as quatro imagens por componente.

## Resultados que alteraram a entrega

- Com o título anterior, o teste leu as tags de ênfase como texto. Com o título corrigido, o teste avançou até a rolagem e detectou que o botão permanecia oculto no WASM com trimming. O contêiner correto já estava rolando. Preservar construtores e propriedades de `ScrollPositionInfo` na ligação do assembly fez o botão aparecer e retornar ao topo em 390 e 1280 px.
- O gerador passou a apontar 15 componentes para os exemplos exercitados. No formulário, as duas regressões de validação submetem o valor inválido, observam a mensagem e confirmam seu desaparecimento após a correção.
- A localização inicial do splitter excedeu o prazo na varredura paralela. A repetição isolada na mesma publicação passou. Os dois registros estão no arquivo de evidências.
- Os testes atuais registraram 2.523 aprovações na biblioteca, 60 no gerador, 33 no MCP e 16 nos fluxos selecionados do WASM Chromium. O CI de Pages executa as novas regressões e arquiva captura e trace quando falham.

## Tecnologia assistiva

Orca 43.1 e Chromium 156 em um desktop Debian 12 isolado. O leitor anunciou o resumo de validação e as mensagens dos campos nome, e-mail e senha. O diálogo recebeu o foco e o leitor anunciou seu papel e o botão de confirmação. **Após Escape, o foco terminou no link “Pular para o conteúdo” nas duas execuções com Orca.** O aceite de retorno ao acionador continua aberto. No gráfico, o leitor anunciou o título Receita, as dimensões da tabela, o cabeçalho Categoria e os valores associados ao cabeçalho Valor. O registro de fala e os estados de foco acompanham a matriz. O aparelho físico estava indisponível.

## Gráfico

Mesmo SDK, configuração Release, máquina, dados e harness bUnit nas duas árvores. As quatro execuções alternaram na ordem atual, base, base, atual. Cada mediana usa 14 amostras depois do descarte das duas primeiras por tamanho e execução. As alocações são do processo. A base Git `bccda65` renderizava zero linhas na tabela de leitura e a revisão atual renderiza uma por ponto. A comparação inclui esse acréscimo funcional e não isola o custo da captura única dos dados. Os números servem de referência local para futuras comparações na mesma configuração.

| Pontos | Base (ms) | Base (MiB) | Atual (ms) | Atual (MiB) |
|---:|---:|---:|---:|---:|
| 100 | 4.1 | 0.33 | 2.6 | 0.48 |
| 1000 | 9.3 | 1.12 | 21.7 | 2.51 |
| 10000 | 179.5 | 9.37 | 274.7 | 43.49 |

## Evidências por componente

O JSON inclui os nomes e as referências dos testes passados. A coluna de testes conta vínculos identificados por componente. O traço nas colunas de interação significa que o ensaio de rota não registrou aquela interação. O hover verifica a entrega do ponteiro e o foco verifica o elemento ativo. Uma linha aprovada na varredura confirma o cenário indicado; a comprovação de todas as combinações de parâmetros e de todos os estados permanece limitada aos testes listados.

| Componente | Rota | Alvo | Conteúdo observado | Estado DOM | Foco | Hover | Testes vinculados |
|---|---|---|---|---|---|---|---:|
| OmniAiConversation | /showcase/ai-conversation | `omni-ai-conversation` | Assistente Omni 👋 Diga "olá" ou pergunte o que a Omni faz. 0 | aria-busy=false, disabled= | Sim | Sim | 15 |
| OmniCitation | /showcase/citation | `omni-citation` | [1] | — | Sim | Sim | 9 |
| OmniMessage | /showcase/message | `omni-message` | VC VocêQual a capital da França? | aria-busy=false | — | — | 10 |
| OmniPromptInput | /showcase/prompt-input | `omni-prompt-input` | 0/500 | disabled=, aria-busy=false | Sim | Sim | 10 |
| OmniStreamingText | /showcase/streaming-text | `.omni-streaming-text` | Resposta Claro! | aria-busy=true | — | — | 11 |
| OmniSuggestionChips | /showcase/suggestion-chips | `omni-suggestion-chips` | ResumirExplicar melhorTraduzirDar um exemplo | — | Sim | Sim | 5 |
| OmniThinkingBlock | /showcase/thinking-block | `omni-thinking` | Mostrar raciocínio | aria-expanded=false | Sim | Sim | 7 |
| OmniButton | /showcase/buttons | `main button.omni-btn` | Default | aria-busy=false | Sim | Sim | 18 |
| OmniFab | /showcase/fab | `omni-fab` | - button "Novo" | aria-busy=false | Sim | Sim | 15 |
| OmniFabMenu | /showcase/fab | `omni-fab-menu` | - group "Criar (vertical)": - button "Criar (vertical)" | aria-expanded=false, aria-busy=false | Sim | Sim | 23 |
| OmniFabMenuItem | /showcase/fab | `.omni-fab-item` | Pasta | aria-busy=false | Sim | Sim | 11 |
| OmniScrollToTopButton | /showcase/fab | `.omni-scroll-top-btn.omni-scroll-top-visible` |  | — | Sim | Sim | 19 |
| OmniSocialButton | /showcase/social-button | `omni-social-btn` | Continuar com Google | — | Sim | Sim | 11 |
| OmniSplitButton | /showcase/split-toggle-button | `omni-split-btn` | Salvar | aria-busy=false | Sim | Sim | 12 |
| OmniToggleButton | /showcase/split-toggle-button | `omni-toggle-btn` | Só atrasados | — | Sim | Sim | 17 |
| OmniChat | /showcase/chat | `omni-chat` | Equipe ForneriaVOBSACLimparsexta-feira, 27 de novembro de 2026BS Bob Silva15:39 Bem-vindos ao chat d | disabled= | Sim | Sim | 17 |
| OmniDataFilter | /showcase/datafilter | `omni-datafilter` | Visual SQLE OU Ativo Igual aSimE OU Cidade Igual aIdade Maior ou igual a Adicionar condição Ad | aria-expanded=false, aria-busy=false | Sim | Sim | 24 |
| OmniDataFilterItem | /showcase/datafilter | `.omni-datafilter-grouphead` | E OU | — | Sim | Sim | 1 |
| OmniDataGrid | /showcase/card | `omni-grid` | #ClienteTotal #1042Marina C.58,90#1041Lucas P.124,50#1040Fernanda S.32,00#1039Rafael S.76,80 | aria-busy=false | — | — | 101 |
| OmniDataGridColumn | /showcase/datagrid | `.omni-grid thead th` | Cliente | — | — | — | 15 |
| OmniDataGridForm | /showcase/data-grid-form | `omni-data-grid-form` | Restaurar layoutAdicionar ClienteE-mailStatusAções Marina Costamarina@exemplo.comAtivoEditarAlternar | aria-busy=false, aria-expanded=false | Sim | Sim | 29 |
| OmniDataImport | /showcase/data-import | `omni-data-import` | Selecione um arquivo CSV ou TSV Até 5 MB e 10.000 linhas | — | Sim | — | 5 |
| OmniDayView | /showcase/scheduler | `.omni-scheduler >> nth=0 >> .omni-scheduler-timeview` | sex. 27 08:0009:0010:0011:0012:0013:0014:0015:0016:0017:0018:0019:0020:0021:0022:0023:0010:00 Online | — | Sim | Sim | 1 |
| OmniDiagramCanvas | /showcase/diagram | `omni-diagram` | Done AprovarInícioWorkflowDone Revisar pedidoOperaçãoAprovar | — | Sim | Sim | 30 |
| OmniDropZone | /showcase/dropzone | `omni-dropzone` | To do 2Importar massa de teste Marina · 3 hAjustar zoom do mapa Caio · 2 h | — | Sim | Sim | 11 |
| OmniDropZoneContainer | /showcase/dropzone | `.omni-dropzone` | To do 2Importar massa de teste Marina · 3 hAjustar zoom do mapa Caio · 2 h | — | Sim | Sim | 15 |
| OmniDropZoneItem | /showcase/dropzone | `.omni-dropzone-item` | Importar massa de teste Marina · 3 h | — | — | — | 5 |
| OmniFileManager | /showcase/file-manager | `omni-file-manager` | Nova pasta Renomear Excluir Enviar Baixar / | disabled=, aria-selected=false | Sim | Sim | 6 |
| OmniGantt | /showcase/gantt | `.omni-gantt` | 18/11/2026 – 03/01/2027 DiaSemanaMêsAno TarefaInícioFim%Projeto25/1127/1235%Descoberta25/1102/12100% | — | Sim | Sim | 22 |
| OmniGanttColumn | /showcase/gantt | `.omni-gantt-left` | TarefaInícioFim%Projeto25/1127/1235%Descoberta25/1102/12100%Entrevistas25/1128/11100%Requisitos27/11 | — | Sim | Sim | 1 |
| OmniGanttForm | /showcase/gantt-form | `.omni-gantt` | 20/11/2026 – 11/12/2026 DiaSemanaMêsAno TarefaEntrega P2Testes e documentaçãoPublicação do pacote No | — | Sim | Sim | 3 |
| OmniHtmlEditor | /showcase/html-editor | `omni-he` | Parágrafo Título 1 Título 2 Título 3 Citação Código | aria-busy=false | Sim | Sim | 14 |
| OmniHtmlEditorButton | /showcase/html-editor | `omni-he-btn` | - button "Desfazer" | — | Sim | Sim | 1 |
| OmniKanban | /showcase/kanban | `omni-kanban` | UrgentesSó da AnaA fazer2Ana Souza #101 2 itens · R$ 64,90Bruno Lima #102 1 itens · R$ 32,0 | aria-expanded=true | Sim | Sim | 47 |
| OmniKanbanForm | /showcase/kanban-form | `.omni-kanban` | Backlog1 Revisar tokens de designEm andamento1 Validar navegação por tecladoConcluído0Sem cards | aria-expanded=true | Sim | Sim | 3 |
| OmniMonthView | /showcase/scheduler | `.omni-scheduler-monthview` | Dom.Seg.Ter.Qua.Qui.Sex.Sáb. 1 2 3 4 5 6 7 8 | — | Sim | Sim | 1 |
| OmniMultiDayView | /showcase/scheduler | `.omni-scheduler >> nth=3 >> .omni-scheduler-timeview` | sex. 27sáb. 28 08:0009:0010:0011:0012:0013:0014:0015:0016:0017:0018:0019:0020:0021:0022:0023:0010:00 | — | Sim | Sim | 1 |
| OmniPivotColumn | /showcase/pivot | `.omni-pivot thead` | CategoriaAgostoSetembro | — | — | — | 0 |
| OmniPivotGrid | /showcase/pivot | `omni-pivot` | CategoriaAgostoSetembro Sudeste1200,501500Sul9001100 Anterior Próximo | aria-busy=false, disabled= | Sim | Sim | 15 |
| OmniPivotRow | /showcase/pivot | `.omni-pivot tbody th` | Sudeste | aria-busy=false | Sim | Sim | 0 |
| OmniPivotValue | /showcase/pivot | `.omni-pivot tbody td` | 1200,50 | — | — | — | 0 |
| OmniScheduler | /showcase/scheduler | `omni-scheduler` | Hoje Novembro 2026 Dia Semana Mês | aria-busy=false, aria-selected=false, aria-selected=true | Sim | Sim | 36 |
| OmniSchedulerForm | /showcase/scheduler-form | `main .omni-scheduler` | Hoje sexta-feira, 27 de novembro de 2026 Dia Semana Mêssex. | aria-busy=false, aria-selected=true, aria-selected=false | Sim | Sim | 4 |
| OmniTree | /showcase/tree | `omni-tree` | CardápioPizzasMargherita Calabresa Quatro Queijos Bebidas Sobremesas | aria-selected=false, aria-expanded=true, aria-expanded=false | Sim | Sim | 18 |
| OmniTreeGrid | /showcase/tree-grid | `omni-tree-grid` | ÁreaResponsávelPessoas Omni CommerceDiretoria84EngenhariaMarina32OperaçõesBeatriz28VendasEduardo24 | aria-selected=false, aria-expanded=true, aria-expanded=false | Sim | Sim | 12 |
| OmniTreeGridColumn | /showcase/tree-grid | `main thead` | ÁreaResponsávelPessoas | — | — | — | 1 |
| OmniTreeItem | /showcase/tree | `omni-tree-content` | Cardápio | aria-selected=false, aria-expanded=true | Sim | Sim | 1 |
| OmniTreeLevel | /showcase/tree | `[role=treeitem]` | Cardápio | aria-selected=false, aria-expanded=true | Sim | Sim | 0 |
| OmniVirtualize | /showcase/virtualize | `omni-virtualize` | #1 Produto #00001 — variante 37 Bebida R$ 10,31#2 Produto #00002 — variante 74 | — | — | — | 7 |
| OmniWeekView | /showcase/scheduler | `.omni-scheduler >> nth=0 >> .omni-scheduler-timeview` | dom. 22seg. 23ter. 24qua. 25qui. 26sex. 27sáb. 28 08:0009:0010:0011:0012:0013:0014: | — | Sim | Sim | 1 |
| OmniWorkflowDesigner | /showcase/workflow-designer | `omni-workflow-designer` | Desfazer Refazer PróximoInícioPróximo Aprovar pedidoAprovado | disabled=, aria-busy=false | Sim | Sim | 6 |
| OmniYearPlannerView | /showcase/scheduler | `.omni-scheduler >> nth=1 >> .omni-scheduler-yeargrid` | Dom.Seg.Ter.Qua.Qui.Sex.Sáb.Dom.Seg.Ter.Qua.Qui.Sex.Sáb.Dom.Seg.Ter.Qua.Qui.Sex.Sáb.Dom.Seg.Ter.Qua. | — | Sim | Sim | 2 |
| OmniYearTimelineView | /showcase/scheduler | `.omni-scheduler >> nth=1 >> .omni-scheduler-yeargrid` | 12345678910111213141516171819202122232425262728293031Jan. 123456789101112131415161718192021222324252 | — | Sim | Sim | 1 |
| OmniYearView | /showcase/scheduler | `.omni-scheduler-yearview` | Janeiro DSTQQSS 28293031123456789101112131415161718192021222324252627282930311234567Fevereiro DSTQQS | disabled= | Sim | Sim | 1 |
| OmniAccordion | /showcase/accordion | `omni-accordion` | Conta Informações pessoais, foto, contato. Nome E-mail Segurança Senha, 2FA, sessões ativas. Notif | aria-expanded=false | Sim | Sim | 6 |
| OmniAccordionItem | /showcase/accordion | `omni-accordion-item` | Conta Informações pessoais, foto, contato. Nome E-mail | aria-expanded=false | Sim | Sim | 9 |
| OmniAlert | /showcase/alert | `omni-alert` | Informação Essa é uma mensagem informativa que precisa permanecer visível na página. | — | — | — | 14 |
| OmniAvatar | /showcase/avatar | `omni-avatar` | AF | — | — | — | 12 |
| OmniAvatarGroup | /showcase/avatar-group | `omni-avatar-group` | MT DA CM RL+3 | — | — | — | 7 |
| OmniBadge | /showcase/card | `omni-badge` | POPULAR | — | — | — | 14 |
| OmniBarcode | /showcase/barcode | `omni-barcode` | PED-2024-001823 | — | — | — | 11 |
| OmniCard | /showcase/card | `omni-card` | SimplesHeader + corpoConteúdo principal do card. | — | — | — | 20 |
| OmniCardBody | /showcase/card | `.omni-card-body` | Conteúdo principal do card. | — | — | — | 6 |
| OmniCardGroup | /showcase/card-group | `omni-card-group` | ReceitaR$ 48.200 ▲ 12%Pedidos1.284 ▲ 8%Ticket médioR$ 37,50 ▲ 3% | — | — | — | 5 |
| OmniCardMedia | /showcase/card | `omni-card-media-content` | Overlay Conteúdo sobreposto à imagem. | — | — | — | 10 |
| OmniCarousel | /showcase/carousel | `omni-carousel` |  | aria-busy=false | Sim | Sim | 17 |
| OmniCarouselItem | /showcase/carousel | `omni-carousel-item` |  | — | Sim | Sim | 0 |
| OmniChart | /showcase/chart | `omni-chart` | 0240048007200960012000SegTerQuaQuiSexSáb Receita: Seg · 8200Receita: Ter · 9100Receita: Qua · 8750Re | — | — | — | 19 |
| OmniChip | /showcase/stack | `omni-chip` | Pizza Salgada | — | Sim | Sim | 10 |
| OmniConnectionStatus | /showcase/connection-status | `omni-connection-status` | Rede: Disponível API: Não verificado Sessão interativa: Não verificadoTentar novamente | aria-busy=false | Sim | Sim | 2 |
| OmniDescriptionItem | /showcase/description-list | `omni-desc-item` | Plano Pro | — | — | — | 2 |
| OmniDescriptionList | /showcase/description-list | `omni-desc` | Plano Pro Cobrança Mensal · R$ 99,00 E-mail marina@forno.com.br Status Ativo Criado em 12/03/2025 Fu | — | — | — | 7 |
| OmniDiffViewer | /showcase/diff-viewer | `omni-diff-viewer` | Comparação de texto Linha anteriorLinha atualComparação de texto 11 Pedido 20482 −Status: recebido2 | — | Sim | Sim | 3 |
| OmniDocumentViewer | /showcase/document-viewer | `omni-document-viewer` | Instruções de atendimento − 100% +Conferir os itens do pedido. Confirmar o endereço e a forma de ent | aria-busy=false | Sim | Sim | 3 |
| OmniEmptyState | /showcase/empty-state | `omni-empty` | Nenhum pedido aindaQuando chegarem pedidos, eles aparecem aqui.Novo pedido | — | Sim | Sim | 5 |
| OmniIcon | /showcase/buttons | `.omni-btn .omni-icon` | SPAN | — | — | — | 10 |
| OmniImage | /showcase/image | `omni-image` | - img "Exemplo Cover" | — | — | — | 10 |
| OmniKbd | /showcase/kbd | `omni-kbd` | ⌘ | — | — | — | 5 |
| OmniLabel | /showcase/taginput | `omni-label` | Tags do produto | — | — | — | 12 |
| OmniLink | /showcase/label-link | `omni-link` | Link padrão (Default) | — | Sim | Sim | 11 |
| OmniMarkdown | /showcase/markdown | `omni-markdown` | Omni.Blazor :) OmniMarkdown renderiza Markdown com um parser próprio em C#. Recursos Headings, negri | — | Sim | Sim | 18 |
| OmniNotificationCenter | /showcase/notification-center | `omni-notification-center` | NotificaçõesMarcar página como lidaAtualização do pedido 1Não lidaO pedido foi atualizado e pode ser | aria-busy=false, disabled= | Sim | Sim | 2 |
| OmniOptionCard | /showcase/option-card | `omni-option-card` | TrialR$ 0 /mês14 dias grátis, todos os recursos. | — | Sim | Sim | 6 |
| OmniProgress | /showcase/progress | `omni-progress` | DIV | — | — | — | 10 |
| OmniProgressCircular | /showcase/progress-circular | `omni-progress-circular` | 65% | — | — | — | 24 |
| OmniQRCode | /showcase/qrcode | `.omni-qrcode-svg` | - img "https://forneria.com" | — | — | — | 10 |
| OmniResult | /showcase/result | `omni-result` | Tudo certo!Sua operação foi concluída com sucesso. | — | — | — | 13 |
| OmniSkeleton | /showcase/skeleton | `omni-skeleton` | SPAN | aria-busy=true | — | — | 8 |
| OmniSparkline | /showcase/sparkline | `omni-sparkline` | - img "Minigráfico" | — | — | — | 12 |
| OmniSpinner | /showcase/loading | `.omni-spinner` | - status "Carregando": - img | — | — | — | 9 |
| OmniStat | /showcase/stat | `omni-stat` | UPTIME99,98% | — | — | — | 9 |
| OmniStatGroup | /showcase/stat-group | `omni-stat-group` | ReceitaR$ 48.200+12,4%vs ontem Pedidos1.284+8,1%vs ontem Ticket médioR$ 37,50+3,2%vs ontem Conversão | — | — | — | 5 |
| OmniStatusBadge | /showcase/description-list | `omni-status` | Ativo | — | — | — | 14 |
| OmniTimeline | /showcase/timeline | `omni-timeline` | NOV 2025 Lançamento da versão 1.0 da Omni.Blazor. SET 2025 Beta pública com 120 componentes e tema e | — | — | — | 25 |
| OmniTimelineItem | /showcase/timeline | `omni-timeline-item` | NOV 2025 Lançamento da versão 1.0 da Omni.Blazor. | — | — | — | 12 |
| OmniTransferQueue | /showcase/transfer-queue | `omni-transfer-queue` | Transferências0Nenhum registro encontrado. | — | — | — | 1 |
| OmniCompareValidator | /showcase/form-validation | `As senhas não conferem.` | As senhas não conferem. | — | — | — | 9 |
| OmniCustomValidator | /showcase/form-validation | `Já cadastrado.` | Já cadastrado. | — | — | — | 4 |
| OmniDataAnnotationValidator | /showcase/form-validation | `form :text-is("Use até 8 caracteres na referência.")` | Use até 8 caracteres na referência. | — | — | — | 5 |
| OmniDataForm | /showcase/data-form | `omni-data-form` | IdentificaçãoDados principais e regras dependentes do tipo de pessoa.NomeNome usado em documentos e  | aria-expanded=false, aria-busy=false | Sim | Sim | 44 |
| OmniDataFormWizard | /showcase/data-form-wizard | `omni-data-form-wizard` | 1 ContaIdentificação e acesso2 PerfilTipo de cadastro3 ConfirmaçãoRevisão finalContaIdentificação e  | disabled=, aria-busy=false | Sim | Sim | 5 |
| OmniEmailValidator | /showcase/form-validation | `Formato de e-mail inválido.` | Formato de e-mail inválido. | — | — | — | 9 |
| OmniForm | /showcase/form-validation | `main form` | Nome Email Idade SenhaMínimo 8 caracteres. Cadastrar Limpar | aria-busy=false | Sim | Sim | 26 |
| OmniLengthValidator | /showcase/form-validation | `Mínimo 8 caracteres.` | Mínimo 8 caracteres. | — | — | — | 8 |
| OmniPropertyGrid | /showcase/property-grid | `omni-property-grid` | Propriedades do painel TítuloAtualização automáticaIntervalo (segundos) | — | Sim | Sim | 5 |
| OmniRangeValidator | /showcase/form-validation | `form :text-is("Escolha de 1 a 10 unidades.")` | Escolha de 1 a 10 unidades. | — | — | — | 8 |
| OmniRegexValidator | /showcase/form-validation | `CEP deve ser 00000-000.` | CEP deve ser 00000-000. | — | — | — | 5 |
| OmniRequiredValidator | /showcase/form-validation | `E-mail é obrigatório.` | E-mail é obrigatório. | — | — | — | 6 |
| OmniValidationMessage | /showcase/form-validation | `.omni-validation-message` | Informe um nome. | — | — | — | 11 |
| OmniValidationSummary | /showcase/form-validation | `form .omni-alert[role=alert]` | Não consegui salvar — verifique:Informe seu nome.Email é obrigatório.Defina uma senha. | — | — | — | 12 |
| OmniAutoComplete | /showcase/select | `omni-input-group` | Selecione... | aria-expanded=false | Sim | Sim | 14 |
| OmniCalendar | /showcase/datepicker | `.omni-calendar` | NOVEMBRO 2026DSTQQSS 123456789101112131415161718192021222324252627282930123456789101112 | — | Sim | Sim | 12 |
| OmniCheckBox | /showcase/chat | `omni-check` | Conversa ao vivo (os outros digitam e respondem sozinhos) | — | Sim | Sim | 9 |
| OmniCheckBoxList | /showcase/label-link | `omni-check-list` | Dinheiro Pix Crédito Débito | — | Sim | Sim | 7 |
| OmniColorPicker | /showcase/colorpicker | `omni-input-group` | #d97706 | aria-expanded=false | Sim | Sim | 19 |
| OmniDatePicker | /showcase/datepicker | `omni-input-group` | - textbox "DD/MM/YYYY" - button "Abrir calendário" | aria-expanded=true | Sim | Sim | 13 |
| OmniDateRangePicker | /showcase/datepicker | `omni-daterange` | Selecionar período | aria-expanded=false | Sim | Sim | 13 |
| OmniEntityPicker | /showcase/entity-picker | `omni-input` | Café Aurora — Campinas | aria-expanded=false | Sim | Sim | 17 |
| OmniFileUpload | /showcase/upload | `omni-upload` | Anexar contrato PDF · até 10 MB | — | Sim | Sim | 11 |
| OmniFormField | /showcase/grid | `omni-field` | Nome | — | Sim | Sim | 19 |
| OmniListBox | /showcase/selection-extras | `omni-listbox` | Mesa 01Mesa 02Mesa 03Mesa 04Mesa 05Balcão 1Balcão 2Varanda 1Varanda 2Varanda 3 | aria-selected=false, aria-selected=true | Sim | Sim | 8 |
| OmniMaskedTextBox | /showcase/masked | `omni-input` | - textbox "000.000.000-00" | — | Sim | Sim | 8 |
| OmniMentionInput | /showcase/mention-input | `omni-mention-input` | - combobox "Sugestões de menção" | aria-expanded=false | Sim | Sim | 4 |
| OmniMultiListBox | /showcase/selection-extras | `omni-listbox` | Mesa 01Mesa 02Mesa 03Mesa 04Mesa 05Balcão 1Balcão 2Varanda 1Varanda 2Varanda 3 | aria-selected=false, aria-selected=true | Sim | Sim | 16 |
| OmniMultiSelect | /showcase/selection-extras | `omni-multiselect` | TradicionalEspecial | aria-expanded=false | Sim | Sim | 11 |
| OmniNumeric | /showcase/numeric | `omni-numeric` |  | — | Sim | Sim | 17 |
| OmniPassword | /showcase/stepper | `omni-input-group` | - textbox - button "Mostrar senha" | — | Sim | Sim | 13 |
| OmniPasswordStrength | /showcase/password-strength | `omni-pwstrength` | Força da senha — Pelo menos 10 caracteres Uma letra maiúscula Uma letra minúscula Um número | — | — | — | 12 |
| OmniPickList | /showcase/picklist | `omni-picklist` | DisponíveisHTMLCSSJavaScriptTypeScriptBlazorRazor SelecionadosC# | aria-selected=false, disabled=, aria-busy=false | Sim | Sim | 15 |
| OmniQtyStepper | /showcase/qty-stepper | `omni-qty-stepper` | − 3 + | — | Sim | Sim | 10 |
| OmniRadio | /showcase/checkbox-switch-radio | `.omni-radio` | PIX (sem taxa) | — | Sim | Sim | 6 |
| OmniRadioGroup | /showcase/checkbox-switch-radio | `.omni-radio-group` | PIX (sem taxa) Cartão de crédito Dinheiro Voucher refeição | — | Sim | Sim | 6 |
| OmniRating | /showcase/slider-rating | `omni-rating` | - slider "Avaliação 3 de 5" | — | Sim | Sim | 13 |
| OmniRecurrenceEditor | /showcase/recurrence-editor | `omni-recurrence-editor` | Frequência DiáriaSemanalMensal Intervalo Início Horário local Fuso horário Quantidade de ocorrências | — | Sim | Sim | 3 |
| OmniSecurityCode | /showcase/security-code | `omni-seccode` | - textbox "Dígito 1" - textbox "Dígito 2" - textbox "Dígito 3" - textbox "Dígito 4" - textbox "Dígit | — | Sim | Sim | 12 |
| OmniSelect | /showcase/select | `omni-input-group` | Selecione... | aria-expanded=false | Sim | Sim | 17 |
| OmniSignaturePad | /showcase/signature-pad | `omni-signature-pad` | Desfazer Limpar Aguardando assinatura | aria-disabled=false, disabled= | Sim | Sim | 6 |
| OmniSlider | /showcase/slider-rating | `omni-slider` | 60 | — | Sim | Sim | 16 |
| OmniSpeechToText | /showcase/speech-to-text | `button[aria-label*="grava"]` | - button "Iniciar gravação" | aria-busy=false | Sim | Sim | 3 |
| OmniSpeechToTextButton | /showcase/speech-to-text | `omni-speech-btn` | Anotar | aria-busy=false | Sim | Sim | 8 |
| OmniSwitch | /showcase/tour | `omni-switch` | - checkbox "\"Não mostrar de novo\" (persiste por TourId)" | — | Sim | Sim | 10 |
| OmniTagInput | /showcase/taginput | `omni-taginput` | destaquenovo | aria-expanded=false | Sim | Sim | 25 |
| OmniTextArea | /showcase/textbox | `omni-input` | - textbox "Digite algo..." | — | Sim | Sim | 9 |
| OmniTextBox | /showcase/grid | `omni-input` | - textbox "Maria" | — | Sim | Sim | 19 |
| OmniTimePicker | /showcase/datepicker | `.omni-time-cells` | HORA : MINUTO | — | Sim | Sim | 11 |
| OmniVirtualKeyboard | /showcase/virtual-keyboard | `omni-vkb` | 1234567890qwertyuiopasdfghjklç⇧zxcvbnm⌫?!#Espaço-,.; | — | Sim | Sim | 26 |
| OmniAppBar | /showcase/a11y | `.omni-header` | O Omni.Blazor Components Get started GitHub | aria-expanded=false | Sim | Sim | 10 |
| OmniAppearanceToggle | /showcase/appearance-toggle | `omni-app-tog` | - 'button "Modo de aparência: Sistema"' | aria-busy=false | Sim | Sim | 9 |
| OmniAuthLayout | /showcase/auth-layout | `omni-auth` | Entrar Bem-vindo de volta. Acesse sua conta. Continuar com Google ou Continuar | — | Sim | Sim | 4 |
| OmniBanner | /showcase/banner | `omni-banner` | Você está no ambiente de homologação. | — | Sim | Sim | 9 |
| OmniBento | /showcase/bento | `omni-bento` | ReceitaR$ 11.266,65▲ +18,4%vs ontem Pedidos142▲ +9,2%vs ontem Ticket médioR$ 79,34▲ +8,4%vs ontem Ca | — | — | — | 15 |
| OmniBentoItem | /showcase/bento | `omni-bento-item` | ReceitaR$ 11.266,65▲ +18,4%vs ontem | — | — | — | 14 |
| OmniBrand | /showcase/layout | `omni-brand` | F Forneria | — | — | — | 8 |
| OmniBreakpointProvider | /showcase/breakpoints | `.omni-card:has-text("Layout")` | Layout Xl🖥️ Desktop — full layout, cards 3+ colunas, panel direito habilitado. | — | — | — | 2 |
| OmniCol | /showcase/grid | `omni-col` | 13 | — | — | — | 9 |
| OmniContainer | /showcase/container | `omni-container` | conteúdo centralizado · max-width: 640px | — | — | — | 14 |
| OmniCulturePicker | /showcase/culture-picker | `omni-culture-picker` | Português | aria-expanded=false | Sim | Sim | 14 |
| OmniCultureScope | /showcase/localization | `omni-culture-scope` | Português · pt-BR quarta-feira, 12 de agosto de 2026 14:30:00 R$ 12.345,67 | aria-expanded=true | Sim | Sim | 4 |
| OmniDrawer | /showcase/wireframes/appbar-left-drawer-persistent | `.omni-sidebar` | MenuDashboard Pedidos12 Clientes847 Produtos Análise Configurações | — | Sim | Sim | 15 |
| OmniDrawerToggle | /showcase/wireframes/left-right-drawer | `.omni-drawer-toggle` | - button "Alternar navegação" | — | Sim | Sim | 6 |
| OmniFooter | /showcase/wireframes/marketing | `.omni-footer` | F Forneria © 2026 Forneria · Vila Madalena | — | — | — | 6 |
| OmniHidden | /showcase/hidden | `strong:text-matches("Visível&#124;Escondido")` | ✓ Visível | — | — | — | 5 |
| OmniLayout | /showcase/layout | `.omni-layout` | O Omni.Blazor Components Get started GitHub 151 componente | aria-expanded=false, aria-expanded= | Sim | Sim | 11 |
| OmniMain | /showcase/a11y | `main.omni-body` | 151 componentes Visão geral 15Bem-vindoComeçarAcessibilidade (a11y)Appea | aria-expanded= | Sim | Sim | 7 |
| OmniMasonry | /showcase/masonry | `omni-masonry` | Resumo do dia142 pedidos · R$ 11.266 em receita.Avaliação“Melhor pizza da região, entrega rápida e a | — | — | — | 7 |
| OmniMediaQuery | /showcase/media-query | `p:has-text("Estado atual:")` | Estado atual: 💻 desktop | — | — | — | 0 |
| OmniPaneHeader | /showcase | `omni-pane-head` | Omni.BlazorProduction-minded Blazor components for .NET 10 — typed APIs, accessible interactions and | — | — | — | 9 |
| OmniPaneToolbar | /cadastros/categorias | `.omni-pane-toolbar` | Nova categoria | aria-busy=false | Sim | Sim | 5 |
| OmniParallax | /showcase/parallax | `omni-parallax` | Omni.Blazor Parallax simples | — | — | — | 7 |
| OmniParallaxLayer | /showcase/parallax | `omni-parallax-layer` | DIV | — | — | — | 9 |
| OmniRow | /showcase/grid | `omni-row-grid` | 131313131313131313131313 | — | — | — | 5 |
| OmniSplitAsideLabel | /cadastros/categorias | `.omni-split-aside-label` | Cadastros | — | — | — | 5 |
| OmniSplitView | /showcase/layout | `omni-split` | 151 componentes Visão geral 15Bem-vindoComeçarAcessibilidade (a11y)Appea | aria-expanded= | Sim | Sim | 8 |
| OmniSplitter | /showcase/splitter | `omni-splitter` | AB | — | Sim | Sim | 11 |
| OmniSplitterPane | /showcase/splitter | `main .omni-splitter-pane` | A | — | — | — | 4 |
| OmniStack | /showcase/stack | `omni-stack` | Salvar Cancelar ⌘S | aria-busy=false | Sim | Sim | 14 |
| OmniSwipeArea | /showcase/swipearea | `omni-swipearea` | ÚLTIMA DIREÇÃO DETECTADA None Arraste em qualquer direção (>100 px) e solte. | — | — | — | 9 |
| OmniTheme | /showcase/theme-picker | `.omni-pane-head` | OmniThemePicker + Layout DensityDropdown plug-and-play para trocar accent, dark mode e densidade — a | — | — | — | 6 |
| OmniThemePicker | /showcase/theme-picker | `.omni-theme-picker-btn` |  | — | Sim | Sim | 3 |
| OmniToolBar | /showcase/wireframes/appbar-toolbar | `.omni-subheader` | Início Pedidos12 Clientes Análise ConfiguraçõesOnline | — | Sim | Sim | 5 |
| OmniEyebrow | /showcase/marketing | `omni-eyebrow` | 14 DIAS GRÁTIS · SEM CARTÃO | — | — | — | 7 |
| OmniHero | /showcase/marketing | `.omni-hero` | LANÇAMENTO · SPRINT 2Componentes Blazor feitos para você.Inspirados no design Forneria — paleta crea | aria-busy=false | Sim | Sim | 9 |
| OmniMosaic | /showcase/marketing | `omni-mosaic` | BurgersPONTO · COMBO HUB4 CANAIS · TEMPO REAL PizzasSABORES · 1/2+1/2 Cardápio digital · QRSEM APP · | — | — | — | 6 |
| OmniMosaicCard | /showcase/marketing | `omni-mosaic-card` | BurgersPONTO · COMBO | — | — | — | 10 |
| OmniBreadcrumb | /showcase/breadcrumb | `omni-breadcrumb` | Cadastros/Clientes/Editar — Marina Costa | — | Sim | Sim | 7 |
| OmniExitPrompt | /showcase/exit-prompt | `[role=dialog]` | Sair sem salvar?Você tem alterações não salvas. Deseja sair mesmo assim? Continuar editando Sair sem | aria-busy=false | Sim | Sim | 6 |
| OmniGlobalSearch | /showcase/global-search | `omni-global-search` | Digite para buscar | aria-expanded=false | Sim | Sim | 7 |
| OmniHotkey | /showcase/hotkeys | `.omni-toast-summary:has-text("Salvo")` | Salvo | — | — | — | 8 |
| OmniMenuBar | /showcase/menubar | `omni-menubar` | Visão geral Pedidos28 Em abertoAguardando confirmação4 Na cozinhaEm preparação agora12 Prontos | aria-expanded=false | Sim | Sim | 18 |
| OmniMenuBarItem | /showcase/menubar | `omni-menubar-item` | Visão geral | — | Sim | Sim | 7 |
| OmniPagination | /showcase/pagination | `omni-pagination` | 1–10 de 20012…20 | disabled=, aria-busy=false | Sim | Sim | 13 |
| OmniPanelMenu | /showcase/panel-menu | `.omni-showcase-body .omni-panel-menu` | Dashboard PDV3 | — | Sim | Sim | 20 |
| OmniPanelMenuItem | /showcase/panel-menu | `.omni-showcase-body .omni-panel-menu-item` | Dashboard | — | Sim | Sim | 14 |
| OmniPanelMenuSection | /showcase/panel-menu | `omni-sidebar-section-label` | Operação | — | — | — | 0 |
| OmniSegmentedControl | /showcase/card | `omni-segmented` | GeralVendasEquipe | — | Sim | Sim | 8 |
| OmniStep | /showcase/stepper | `.omni-stepper-body` | Etapa 1 — dados básicos. E-mail Senha | — | Sim | Sim | 2 |
| OmniStepper | /showcase/stepper | `omni-stepper` | ContaEmail e senha EstabelecimentoNome e segmento PlanoTrial 14 dias ConfirmaçãoRevisar e criar Etap | disabled=, aria-busy=false | Sim | Sim | 6 |
| OmniTabItem | /showcase/tabs | `main [role=tabpanel]` | Conteúdo da aba Detalhes. Aqui ficaria o formulário principal de edição. Inclui campos, configuraçõe | — | — | — | 12 |
| OmniTabs | /showcase/tabs | `omni-tabs` | DetalhesHistóricoPermissõesIntegrações Conteúdo da aba Detalhes. Aqui ficaria o formulário principal | aria-selected=true, aria-selected=false | Sim | Sim | 16 |
| AlertDialog | /showcase/dialog | `.omni-prompt` | Seu plano atual permite 3 pontos de venda. Entendi | aria-busy=false | Sim | Sim | 7 |
| ConfirmDialog | /showcase/dialog | `.omni-prompt` | Tem certeza que deseja prosseguir? Cancelar Confirmar | aria-busy=false | Sim | Sim | 7 |
| OmniBottomSheet | /showcase/bottom-sheet | `[role=dialog]` | Filtros de pedido Selecione os filtros que deseja aplicar: Em produção Pronto pra retirada Entregue | aria-busy=false | Sim | Sim | 13 |
| OmniCommandPalette | /showcase/command-palette | `.omni-cmdk` | ESC NavegaçãoIr para Dashboardg dAçõesNovo pedidoCtrl+Shift+PBuscar clienteContaAparênciaConfiguraçõ | aria-expanded=true, aria-selected=true, aria-selected=false | — | — | 33 |
| OmniConfirmPrompt | /showcase/confirm-prompt | `omni-confirm-prompt` | Excluir loja Esta ação é irreversível — todos os dados da loja serão apagados. Digite "minha-loja" p | disabled= | Sim | Sim | 6 |
| OmniContextMenuHost | /showcase/context-menu | `[role=menu]` | Atualizar⌘RInspecionarF12Copiar link | — | Sim | Sim | 5 |
| OmniDialogHost | /showcase/dialog | `[role=dialog]` | CompactoModal pequeno com apenas 320px de largura. Entendi | aria-busy=false | Sim | Sim | 3 |
| OmniMenu | /showcase/popover | `.omni-menu` | Renomear Duplicar⌘D Compartilhar Excluir | — | Sim | Sim | 6 |
| OmniMenuItem | /showcase/popover | `.omni-menu-item` | Renomear | — | Sim | Sim | 11 |
| OmniMenuSeparator | /showcase/popover | `.omni-menu-sep` | - separator | — | — | — | 5 |
| OmniNotificationHost | /showcase/notification | `.omni-toast-summary` | Atenção | — | — | — | 4 |
| OmniOverlay | /showcase/overlay | `.omni-overlay` | Click fora ou Esc fecha. Click dentro NÃO fecha. | — | — | — | 12 |
| OmniOverlayHosts | /showcase/dialog | `[role=dialog]` | CompactoModal pequeno com apenas 320px de largura. Entendi | aria-busy=false | Sim | Sim | 2 |
| OmniPopover | /showcase/popover | `omni-popover-wrap` | Mais opções | aria-busy=false | Sim | Sim | 14 |
| OmniTooltipHost | /showcase/tooltip | `.omni-tooltip` | Usuários online agora: 4 | — | — | — | 3 |
| OmniTour | /showcase/tour | `[role=dialog]` | Busca Encontre qualquer coisa rapidamente. Conteúdo rico é permitido aqui. 1 / 3 Próximo | — | Sim | Sim | 3 |
| OmniTourHost | /showcase/tour | `[role=dialog]` | BuscaEncontre qualquer coisa rapidamente. 1 / 4 Próximo | — | Sim | Sim | 9 |
| OmniTourStep | /showcase/tour | `[role=dialog]` | Busca Encontre qualquer coisa rapidamente. Conteúdo rico é permitido aqui. 1 / 3 Próximo | — | Sim | Sim | 0 |
