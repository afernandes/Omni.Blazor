# 31 · Evolução após a auditoria

O [PR #111](https://github.com/afernandes/Omni.Blazor/pull/111) integrou os lotes 2 a 6 em da47752. O CI e a implantação do Pages passaram na main. As entregas abaixo fazem parte da etapa seguinte. O candidato local não foi enviado ao NuGet.

## Execução e limites

| Lote | Entrega verificável | Trabalho que permanece aberto |
|---|---|---|
| 7 | Consolidação, changelog, migração, PR, merge e CI. A raiz utiliza index.html e as outras 168 rotas têm arquivos individuais. | A publicação de versão exige decisão própria. |
| 8 | Doze referências de quatro controles no Chromium com foco ou hover, dois temas, três densidades, LTR e RTL. | Cobrir os demais estados, controles e motores com referências próprias. |
| 9 | Testes de axe a 320 px, foco por teclado, nomes, rótulos, contraste nos dois temas e [varredura das 131 rotas](32-acessibilidade.md) sem violações automáticas no Chromium. | Revisão dos resultados inconclusivos em 41 rotas, validação com NVDA e VoiceOver, zoom real, toque físico e avaliação WCAG por componente. |
| 10 | Medição do tempo de interação, retenção de nós, listeners e heap JS em WASM. | O [perfil gerenciado e os limites](33-grade-e-showcase.md) foram exercitados localmente. Falta calibrar em ambiente dedicado. |
| 11 | Exportação CSV continua quando o serviço devolve menos registros que Top. A paginação recupera a última janela após exclusão e ignora respostas atrasadas. | A [grade virtualizada com seleção e TSV](33-grade-e-showcase.md) foi validada localmente. Resta o ensaio de rede com serviço externo. |
| 12 | Análise de sintaxe C# com Roslyn nos componentes e no código gerado pelo Razor. Cinco parâmetros documentados. Os dois usos de Today no Scheduler representam datas civis e pedem decisão sobre fuso. | Análise semântica, controle de falsos positivos e correções automáticas. |
| 13 | Estúdio na página de Theme Picker, com duas amostras, JSON, CSS, contraste de texto, raio e espaçamento. | Fonte, sombra, transição e armazenamento por navegador incluídos. A sincronização por conta depende do aplicativo. |
| 14 | Sete modelos instaláveis com dotnet new. | Integrações remotas, identidade e guias de migração entre bibliotecas. |
| 15 | Exemplo Razor interativo para estados e tamanhos de botão e correção do destino do DataGrid no manifesto. | Alerta, cartão, progresso e grade receberam exemplos interativos. Resta ampliar a cobertura e as fichas de acessibilidade. |
| 16 | ApiCompat para cinco bibliotecas, contrato do comando MCP, assinaturas de configuração com sobrecargas e hashes. | Testes de downgrade, dados persistidos e bloqueio de versões após observar relatórios. |
| 17 | Cadastro local com edição tabulada, substituição de intervalos de linhas, validação e dez níveis de histórico nos modelos CRUD, administração e SaaS. | O [exemplo de estoque](33-grade-e-showcase.md) inclui quatro fórmulas, indicadores e integração por TSV. O editor de fluxos exporta JSON. Fórmulas livres e painéis persistentes continuam fora da demonstração. |
| 18 | MCP validate_component e geração determinística de cadastro e formulário a partir de campos ou de uma classe C#. | Migração assistida, edição geral de Razor, avaliação com um provedor de IA e inferência de regras de negócio. |

## Como reproduzir

### Regressão visual e desempenho

Em Windows, gere o site em pasta limpa. As referências são específicas ao Chromium e ao ambiente de fontes. Execute o perfil isoladamente antes de comparar latências.

```powershell
python -m pip install playwright==1.66.0 Pillow==13.0.0
python -m playwright install chromium --only-shell
dotnet publish src/Forneria.Demo/Forneria.Demo.Wasm -c Release -o artifacts/site
python scripts/prepare_github_pages.py artifacts/site/wwwroot /Omni.Blazor/ --routes-from src/Forneria.Demo/Forneria.Demo.Pages --routes-from src/Forneria.Demo/Forneria.Demo.Wasm
python scripts/visual_regression.py artifacts/site/wwwroot
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario navigation --cycles 500
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario forms --cycles 1000
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario dialog --cycles 1000
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario select --cycles 1000
python scripts/profile_showcase.py artifacts/site/wwwroot --scenario themes --cycles 500
```

Inspecione original, atual e máscara em artifacts/visual. Dimensões diferentes reprovam. O teste tolera até 0,5% de pixels com diferença superior a 16 em algum canal. Use --update apenas para uma alteração intencional e revise os arquivos de test/visual no PR. A CI não atualiza as referências.

A medição descarta o ciclo inicial da série e o conserva no JSON. A navegação entre grid e abas mantém o documento vivo. A amostragem de memória usa o coletor do Chromium, sem medir o heap gerenciado do .NET. O teste de temas troca o atributo CSS, sem simular gravação de preferências.

Nos [cinco ensaios de dezembro](evidencias/evolucao/wasm.json), os contadores de listeners terminaram no valor registrado após o aquecimento. As 500 montagens do grid terminaram com 37 listeners e 2.739 nós. O heap JavaScript passou de 4.937.440 para 7.304.028 bytes. As 1.000 montagens do formulário também terminaram com 37 listeners e 2.739 nós. Houve crescimento no heap após a coleta. A série não identifica a origem desse crescimento. As execuções locais se sobrepuseram e os tempos são exploratórios.

GridRemoteWindowTests usa um provedor simulado com totais de 1.000, 10.000, 100.000 e 1.000.000. O maior caso tem 100 colunas. O teste verifica janelas de dez linhas e o deslocamento da segunda página. Se exclusões invalidam a página atual, o grid consulta a última disponível. Se ela também desaparecer, consulta a primeira. A requisição mais recente continua tendo precedência.

### Modelos e geração

Use um diretório novo fora do repositório para evitar a herança do gerenciamento central de pacotes. O gerador usa AndersonN.Omni.Blazor 0.12.0. O exemplo a seguir registra os comandos no perfil local. Os testes usam um registro temporário isolado.

```powershell
$destino = Join-Path $env:TEMP 'modelos-omni'
python scripts/create_starters.py $destino --model Produto --fields Nome Categoria --verify
dotnet new install $destino
dotnet new omni-crud -n Catalogo
dotnet run --project Catalogo
dotnet new uninstall $destino
```

Também estão disponíveis omni-blazor-server, omni-blazor-wasm, omni-blazor-webapp, omni-dashboard, omni-admin e omni-saas. WebApp e Server usam interatividade Server. O SaaS é um exemplo local de cadastro de organizações. Autorização, isolamento entre clientes e armazenamento persistente ficam a cargo da aplicação.

A opção --source Produto.cs usa Roslyn para ler uma única classe ou record. Projeta propriedades string públicas com get e set públicos. Ignora outros tipos, gera Id próprio e exige preenchimento de cada campo. Confira a projeção antes de usar dados reais. As telas trabalham em memória e perdem as linhas ao recarregar. O histórico de lote é limpo após uma edição individual. O comando python scripts/smoke_starter_browser.py cobre instalação, criação, compilação, inclusão, rejeição atômica, edição, desfazer e refazer no Chromium.

### Ferramentas

Execute dotnet run --project tools/Omni.Blazor.Architecture para o relatório informativo em arquivos C#. O verificador confere uma amostra com diagnósticos conhecidos antes de examinar as duas bibliotecas.

Para incluir a saída do compilador Razor, execute na raiz do repositório em uma cópia limpa.

```powershell
dotnet build Omni.Blazor.slnx -c Release -p:EmitCompilerGeneratedFiles=true
dotnet run -c Release --no-build --project tools/Omni.Blazor.Architecture -- --razor src/Omni.Blazor/obj/Release/net10.0/generated src/Omni.Blazor.Ai/obj/Release/net10.0/generated
```

| Diagnóstico | Indício examinado |
|---|---|
| OMNI001 | Propriedade Parameter sem comentário XML no arquivo C# |
| OMNI002 | Injeção de propriedade IJSRuntime |
| OMNI003 | RootCss expresso por interpolação ou operação binária |
| OMNI004 | Método async void |
| OMNI005 | Timer, PeriodicTimer ou CancellationTokenSource criado e descartado sem referência |
| OMNI006 | ValueChanged.InvokeAsync direto em classe com base FormComponent declarada |
| OMNI007 | Raiz HTML gerada sem AddMultipleAttributes antes do primeiro fechamento |
| OMNI008 | foreach que abre componentes sem SetKey no mesmo laço |
| OMNI009 | Uso direto de Now ou Today |
| OMNI010 | Valor literal de aria-label, title ou placeholder no código gerado |

Os resultados indicam pontos para inspeção. Um fragmento sem elemento raiz próprio, um laço de conteúdo estático e uma data civil podem justificar exceções. Um diagnóstico sozinho não prova uma falha. As verificações sintáticas não resolvem aliases, chamadas indiretas ou todos os caminhos de execução.

No MCP, consulte get_catalog_info e get_component antes de validate_component. Exemplo de argumentos para a nova ferramenta.

```json
{"name":"OmniButton","parameters":{"Variant":"ButtonVariant.Primary","Disabled":"@isBusy","ChildContent":"Salvar"}}
```

A ferramenta inspeciona os nomes declarados, obrigatoriedade e literais booleanos e de enumeração. Expanda bindings antes da chamada. Omita os atributos HTML. Expressões iniciadas por @ exigem compilação no consumidor.

## Comparação local

No Radzen Blazor b400e7bd4, RadzenDataGrid.razor.cs separa virtualização de linhas e grupos e oferece LoadData. O Omni já declara Virtualize, DataProvider, AllowGrouping, Frozen e exportação paginada. O caso que motivou uma alteração foi a resposta curta de um provedor remoto. O ABP d0b88ab1dd organiza comandos de CRUD, políticas e mapeamentos em AbpCrudPageBase.cs. Os modelos gerados aqui usam DataGridFormSchema e mantêm a persistência fora da biblioteca.

O catálogo também já inclui PivotGrid, DataFilter, DiagramCanvas, DocumentViewer, SignaturePad, CommandPalette, Barcode e DiffViewer. A existência desses tipos não demonstra paridade funcional com outros produtos.

## Validação da segunda fase em 12/12/2026

O [PR #112](https://github.com/afernandes/Omni.Blazor/pull/112) passou nas nove verificações do GitHub na revisão 6cffb2e. As análises adicionais de Razor, correções de acessibilidade e a [matriz das 131 rotas](32-acessibilidade.md) foram validadas localmente em uma etapa posterior.

A compilação Release em cópia limpa de 276f285 terminou sem erros ou avisos. A suíte da solução excluiu PublishedRouteSweepBrowserTests e registrou 2.844 aprovações. O teste de catálogo exclusivo do site preparado foi ignorado no servidor e passou no conjunto de 16 testes do site WebAssembly. As 12 imagens de referência ficaram iguais. A verificação de formatação dos quatro arquivos C# adicionais saiu com código zero e aviso de carregamento do workspace.

A validação de consumo dos seis pacotes 0.12.1-alpha.0.33 passou. O ApiCompat não sinalizou incompatibilidade nas cinco bibliotecas comparadas com 0.12.0. A comparação do catálogo apontou 114 adições e nenhuma remoção. Os modelos de projeto têm sua própria versão de referência, indicada acima.
