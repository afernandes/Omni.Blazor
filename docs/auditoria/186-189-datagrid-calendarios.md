# Calendários e DataGrid — lotes 186 a 189

## Correção prioritária dos calendários

No DatePicker e no DateRangePicker o navegador promove o calendário aberto à camada superior nativa. Mesmo com o token de tooltip acima do token de sobreposição, a mensagem do documento ficava atrás do calendário. Nos dois exemplos o teste encontrou o texto no DOM e confirmou a obstrução no centro da mensagem.

O host agora abre a mensagem como popover manual, sem receber foco nem interceptar o ponteiro. O calendário encerra a própria mensagem ao ser desmontado, inclusive quando o usuário pressiona Escape sem mover o mouse. O teste de serviço verifica que uma mensagem posterior de outro controle continua aberta.

Para reproduzir, abra a página DatePicker no catálogo e passe o mouse sobre um domingo desabilitado nos exemplos com feriados. A mensagem deve ficar legível sobre o calendário. Em dezembro de 2026, o dia 25 também mostra “Feriado nacional”. O teste usa domingo para continuar válido após 2026. Veja [CalendarInteractionBrowserTests](../../test/Omni.Blazor.BrowserTests/CalendarInteractionBrowserTests.cs).

## 186 — Edição e operações de formulário

A edição de linha saía do modo de edição antes de concluir o callback de gravação. No teste com três linhas, os quatro controles de edição eram substituídos por três botões de editar ainda durante a gravação. Agora os quatro controles permanecem desabilitados até o retorno e a linha só sai da edição após sucesso. Editar, salvar e cancelar receberam nomes acessíveis localizados.

O cancelamento em linha não dispara RowUpdated. A reversão de alterações feitas diretamente em um objeto por um template continua sob responsabilidade do consumidor. No DataGridForm, os testes existentes cobrem cópia isolada, criação com validação, confirmação de exclusão, limite mínimo e reconciliação de resposta perdida. A auditoria usou os provedores de teste.

## 187 — Filtros, agrupamento, paginação e persistência

A restauração descartava os operadores IsEmpty e IsNotEmpty por falta de valor. Os dois casos passaram a preservar o filtro e retornar da segunda para a primeira página com os registros corretos. Uma configuração com duas ordenações para a mesma propriedade e dois agrupamentos idênticos agora mantém a primeira direção válida e apenas um nível por combinação de propriedade e intervalo. Intervalos diferentes continuam permitidos.

Os cinco casos de edição e restauração em [OmniDataGridTests](../../test/Omni.Blazor.Tests/Components/Data/OmniDataGridTests.cs) falharam antes da correção. A suíte também confere a ordem das gravações assíncronas do estado.

## 188 — Virtualização horizontal e colunas congeladas

Em 100 colunas de 100 px, com 300 px disponíveis, deslocamento de 4.200 px e sem pré-carregamento lateral, a unidade em maiúsculas impedia a virtualização. O teste verifica as posições 1, 43, 44, 45 e 100 para as duas grafias, incluindo as extremidades congeladas. As unidades relativas continuam usando o layout completo.

A medição isolou ParsePxWidth em Release, alternando `100px`, `130px`, ` 136px ` e `120px` um milhão de vezes por rodada. Após aquecimento, GC.GetAllocatedBytesForCurrentThread registrou 40.000.000 bytes por rodada antes e zero depois. A soma de controle foi 121.500.000 em ambas as versões. Numa segunda execução, a mediana das cinco rodadas após aquecimento passou de 794,26 ms para 12,52 ms. Os tempos locais variam com a carga da máquina. A medição cobre a conversão de larguras, sem extrapolação para a renderização da grade inteira.

## 189 — Alinhamento e carregamento

No exemplo de carregamento do catálogo, a barra de Total terminava a 69,05 px da borda direita da célula. A coluna agora é numérica e a barra termina a 14 px da borda nas três densidades. As linhas provisórias ficam ocultas da árvore de acessibilidade e uma mensagem de status localizada identifica o carregamento fora da região ocupada.

| Densidade | Linha com dados em px | Linha provisória em px |
| --- | ---: | ---: |
| Compacta | 35,94 | 33,84 |
| Confortável | 45,94 | 43,84 |
| Espaçosa | 53,94 | 51,84 |

As alturas foram medidas no Chromium. [GridHeaderBrowserTests](../../test/Omni.Blazor.BrowserTests/GridHeaderBrowserTests.cs) verifica o alinhamento, a diferença máxima de 3 px nesse exemplo e o retorno dos valores monetários.

## Verificação

Os builds Release de Server e WebAssembly terminaram sem erros ou avisos. Passaram 2.873 testes da biblioteca, 66 do gerador de manifesto e 39 de scripts. Em navegador foram 72 execuções aprovadas, com repetição de cenários entre ambientes. Foram 25 no Chromium Server, 25 no Chromium WebAssembly, 11 no Firefox Server e 11 no WebKit Server. A verificação de formatação passou com aviso de carregamento do workspace.

A varredura de contraste no Chromium percorreu DataGrid, DatePicker e Tooltip, com 16.080 medições, 16 exclusões e nenhuma superfície complexa ou alerta. O teste de sobreposição usa a ordem de pintura no ponto central, complementada pela inspeção das capturas. Esses testes não abrangem leitores de tela físicos nem todas as combinações de templates e temas. O Playground ficou fora do escopo.
