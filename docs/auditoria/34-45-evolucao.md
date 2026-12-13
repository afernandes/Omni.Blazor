# Evolução do Omni.Blazor nos lotes 34 a 45

## Entregas e limites

| Lote | Recurso | Como validar e limites |
| --- | --- | --- |
| 34 | Consolidação dos lotes anteriores | [PR 112](https://github.com/afernandes/Omni.Blazor/pull/112) integrado em `a9b564ff`. A espera pelo foco após navegação evita interagir com elementos substituídos na hidratação. |
| 35 | DataGrid | Em `/showcase/datagrid`, habilite edição, selecione com Shift ou Ctrl e use F2, Enter, Escape e a alça de preenchimento. A seleção principal controla cópia, recorte e colagem. O consumidor valida o lote inteiro com `ValidatePaste` e aplica em `CellsPasted`. A troca de página ou ordem das colunas descarta o rascunho. Linhas fixas exigem altura uniforme e virtualização vertical desligada. |
| 36 | Planilha | `/showcase/spreadsheet`. O modelo `Workbook` contém abas esparsas. A barra de fórmulas permite edição, preenchimento relativo, formatos, mescla horizontal e histórico de dez operações de dados. Proteger ou alterar a estrutura estabelece uma nova base de histórico. Mesclas desativam a virtualização de colunas. Limite de 10 mil posições editadas por aba e 1 Mi de caracteres no buffer. |
| 37 | Dashboard | `/showcase/dashboard`. O aplicativo fornece os widgets, o template e o layout. Arraste, use botões de reordenação, altere dimensões e restaure o JSON. A restauração aceita apenas identificadores do catálogo de origem, até 100 widgets. |
| 38 | Relatórios | `/showcase/report-viewer` usa dados de demonstração. O contrato `IReportSource` atende páginas, busca e exportação. O exemplo em [StockReport](../../samples/StockReport/) consome OmniReport e exercita PDF, HTML, XLSX e CSV. A aplicação controla impressão por `PrintRequested` e personaliza a página por template. A visualização textual não preserva automaticamente a composição gráfica de um PDF. |
| 39 | Estúdio de temas | `/showcase/theme-picker`. Teste escala de cor, tipografia, densidade, bordas e transições, importação validada, versões e exportação. O SCSS exportado aceita as mesmas propriedades CSS. |
| 40 | Playground | `/showcase/playground` consulta os 219 componentes do manifesto embarcado. Edita valores escalares e enumerações e monta trechos Razor. Button, Alert, Badge, Progress, Stat, Card e Spinner têm prévia direta para parâmetros selecionados. Os demais remetem aos exemplos da rota correspondente. Tipos genéricos, serviços, eventos e templates podem exigir adaptação do trecho. |
| 41 | Formulários | `/showcase/data-form`. O exemplo de orçamento usa rascunho versionado e cálculo com decimal e arredondamento para par. As regras `Calculate` executam em ordem e devem ser determinísticas e idempotentes. |
| 42 | Fluxos | `/showcase/workflow-designer`. Arraste etapas, edite responsáveis e estados, valide conexões e importe uma versão. A simulação ordena o grafo sem disparar ações de negócio. |
| 43 | Acessibilidade | [Comparação de rotas](evidencias/evolucao/acessibilidade-45.json) e [amostras para inspeção](evidencias/evolucao/revisao-43.json). A matriz mantém a validação humana independente do resultado automático. |
| 44 | Escala | `ScaleEvolutionTests` verifica grade com um milhão de registros e mil colunas, planilha com um milhão de posições lógicas, 100 widgets, 500 campos e 10 mil consultas locais sucessivas. O teste de hierarquia recompõe 100 mil nós. Os cenários medem cargas diferentes e não simulam um bilhão de células no DOM. |
| 45 | Preparação de distribuição | O catálogo, o MCP e os consumidores de pacotes devem usar a mesma versão. A publicação depende de tag pelo processo normal de release. |

## Consumo e migração

Instale `AndersonN.Omni.Blazor.Spreadsheet` ou `AndersonN.Omni.Blazor.Reporting` na mesma versão do pacote principal apenas nas aplicações que precisam deles. Mantenha `AddOmniComponents()` e `OmniTheme`. Os três novos componentes usam o namespace `Omni.Blazor.Components`. O painel está no pacote principal.

O adaptador de planilhas `WorkbookExchange` opera em código com `FromCsv`, `ToCsv`, `ReadXlsx` e `WriteXlsx`. O intercâmbio é de valores. Não presuma fidelidade de formatação, execução de fórmulas externas ou compatibilidade completa com Excel. A linguagem de fórmulas tem limites próprios, referências locais e um subconjunto de funções.

O armazenamento padrão de preferências é local ao navegador. Para persistência compartilhada, implemente `IWorkspacePresetStore` com segregação e autorização no servidor. Não use nomes de escopo como controle de acesso. Evite dados sensíveis nos rascunhos locais.

Na comparação com 0.12.0, revise os temas personalizados que usam `--omni-fg-soft`. A luminosidade passou de 0,62 para 0,52 no tema claro e de 0,56 para 0,68 no escuro. A mudança de contraste já integrava o lote 34. Os dois novos pacotes ainda não têm uma versão publicada para comparação binária.

## Verificação reproduzível

Use o diretório raiz. Para navegador, prepare o site com o mesmo caminho base de [visual.yml](../../.github/workflows/visual.yml). O fluxo contém as versões do Chromium e do axe, os comandos de publicação, a geração de rotas e as comparações. A opção manual `endurance` executa mil trocas de tema, cinco mil ciclos de diálogo e mil ciclos de navegação. O resumo exclui o aquecimento, informa P50, P95 e P99 e compara as medianas das cinco primeiras e últimas coletas. Os tamanhos de WASM são somas dos arquivos do diretório de publicação.

```powershell
dotnet build Omni.Blazor.slnx -c Release
dotnet test Omni.Blazor.slnx -c Release --no-build --filter "FullyQualifiedName!~PublishedRouteSweepBrowserTests" -m:1
dotnet run -c Release --no-build --project benchmarks/Omni.Blazor.Benchmarks -- --validate-hierarchy
python -m unittest discover -s scripts -p "test_*.py"
python -m unittest discover -s scripts/tests -p "test_*.py"
python scripts/smoke_packages.py artifacts/packages
python scripts/check_contracts.py artifacts/packages --output artifacts/compatibility
```

Os dois últimos comandos exigem os oito pacotes da mesma compilação no diretório indicado. A varredura de rotas publicadas usa o host WebAssembly preparado. Os testes de Server e WASM têm pré-condições diferentes.

## Resultados locais

- A compilação Release terminou sem erros ou avisos. Os quatro projetos de testes de biblioteca, localização, manifesto e MCP somaram 2.811 aprovações. A cobertura de linhas foi de 82,54% no núcleo, 91,36% na planilha e 93,10% no visualizador.
- O navegador Server em Chromium aprovou 124 testes. O cenário exclusivo do catálogo publicado ficou ignorado nessa configuração e passou na seleção de 18 testes WASM. Também passaram 16 testes focados em WebKit Server. As 12 comparações visuais existentes mantiveram os mesmos pixels. Essas contagens têm interseção.
- O axe 4.10.3 não encontrou violações nas 134 rotas de catálogo. As 41 rotas com resultados inconclusivos da referência anterior continuam em revisão. ReportViewer e Spreadsheet elevaram esse total para 43. Sete rotas novas ou alteradas passaram em 320 pixels com cores forçadas e toque emulado.
- No [ensaio local de escala](evidencias/evolucao/escala-44.json), o P95 de navegação foi de 356,82 ms para a grade e 128,67 ms para as abas. Os sete limites foram atendidos. A contagem mediana de nós e listeners permaneceu estável. O heap JS cresceu 2.751.472 bytes. O ensaio ocorreu durante o desenvolvimento, compartilhando a máquina com outras tarefas. O resultado não estabelece uma garantia para produção.
- Os oito pacotes locais passaram no consumo de teste, incluindo a conferência do manifesto dentro do MCP. As cinco bibliotecas comparáveis passaram em compatibilidade binária. O consumidor anterior executou sem recompilação. O catálogo registrou 166 adições, nenhuma remoção e a alteração de cor descrita acima. A compilação isolada de validação usa versão de desenvolvimento e deve ser refeita no commit de distribuição.

## Protocolo de revisão de acessibilidade

Para cada rota, registre navegador, tecnologia assistiva, versão, tema, largura, escala, passo, resultado e evidência. Abra e feche os controles interativos antes de avaliar referências ARIA. A coleta inclui até cinco alvos por regra. Identificadores transitórios são normalizados. Regras sem alvo exigem inspeção da rota inteira.

1. Confira com teclado, NVDA no Windows e VoiceOver no macOS a ordem de foco, o nome anunciado, os estados e o retorno de foco. Nas tabelas, percorra cabeçalhos e células após rolar a janela virtual.
2. Em DataForm, Hotkeys e PropertyGrid, confira os controles associados a dois rótulos. Registre o nome anunciado e teste a ativação pelos rótulos. Em Citation, DiffViewer e LabelLink, verifique o papel computado antes de aceitar um nome ARIA.
3. Confira contraste em SVG, degradês e superfícies transparentes nos dois temas. Verifique o tamanho e o espaço livre entre alvos compactos de DatePicker, Numeric e DataFilter com toque físico.
4. Teste zoom real de 200% e 400%, direção RTL e alto contraste. Uma janela de 320 pixels e o toque emulado cobrem parte desses comportamentos. Mantenha a revisão humana pendente até obter evidência por cenário.
5. Para cada defeito reproduzido, adicione uma regressão que falhe antes da correção e repita o cenário no navegador. Preserve a referência original de 131 rotas para comparar os resultados históricos.
