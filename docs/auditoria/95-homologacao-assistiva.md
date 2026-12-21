# Lote 95 · Roteiro de avaliação assistiva

As 21 rotas aguardam avaliação humana. Para abrir cada uma, use o caminho indicado na instalação do Showcase em teste. Registre a revisão do código, sistema, navegador, versão do leitor e dispositivo antes de testar.

Execute os fluxos com NVDA no Windows e VoiceOver em dispositivo Apple. Compare o que foi anunciado com o resultado esperado. Confira também a operação por toque em dispositivo físico, o foco visível e o contraste nos temas claro e escuro. Quando um fluxo depender de uma alternativa textual ou de uma ação inacessível, descreva o ponto exato de interrupção.

| Rota | Ação | Resultado esperado | NVDA | VoiceOver | Toque |
| --- | --- | --- | --- | --- | --- |
| `/showcase/auth-layout` | Preencher o formulário sem dados e corrigir um campo. | O erro identifica o campo e a ordem de foco permite corrigi-lo. | Pendente | Pendente | Pendente |
| `/showcase/barcode` | Ler o código sem usar a imagem. | O valor textual é equivalente ao código exibido. | Pendente | Pendente | Pendente |
| `/showcase/chart` | Explorar uma série e seus valores. | A alternativa textual identifica série, categoria e magnitude sem depender de cor. | Pendente | Pendente | Pendente |
| `/showcase/command-palette` | Abrir, buscar, percorrer opções e fechar com Escape. | O leitor anuncia a opção ativa e o foco retorna ao acionador. | Pendente | Pendente | Pendente |
| `/showcase/datafilter` | Adicionar uma condição, alterar o operador e remover a condição. | Cada ação tem nome e o foco permanece em um controle válido. | Pendente | Pendente | Pendente |
| `/showcase/datagrid` | Ordenar, navegar por linhas e rolar a grade agrupada. | Cabeçalhos e índices correspondem à célula mesmo após a virtualização. | Pendente | Pendente | Pendente |
| `/showcase/diagram` | Explorar os nós e conexões. | Origem e destino podem ser identificados sem interpretar setas ou cores. | Pendente | Pendente | Pendente |
| `/showcase/diff-viewer` | Comparar linhas alteradas. | É possível distinguir adições e remoções pela leitura. | Pendente | Pendente | Pendente |
| `/showcase/document-viewer` | Abrir e percorrer o documento de exemplo. | O título, os controles e a ordem de leitura permitem consultar o conteúdo. | Pendente | Pendente | Pendente |
| `/showcase/gantt` | Percorrer tarefas e suas datas. | O leitor permite associar tarefa, início e fim. | Pendente | Pendente | Pendente |
| `/showcase/kbd` | Ler as combinações de teclas. | A sequência é inteligível e não é confundida com um controle acionável. | Pendente | Pendente | Pendente |
| `/showcase/markdown` | Navegar por títulos, listas e links. | A hierarquia e os destinos são compreensíveis. | Pendente | Pendente | Pendente |
| `/showcase/mention-input` | Digitar uma menção e selecionar uma sugestão. | O leitor anuncia resultados e a seleção sem perder o ponto de edição. | Pendente | Pendente | Pendente |
| `/showcase/parallax` | Percorrer o conteúdo com redução de movimento ativada. | As camadas não ocultam texto nem interrompem a leitura. | Pendente | Pendente | Pendente |
| `/showcase/pivot` | Percorrer os gráficos local e remoto e expandir um grupo. | Conferir rótulos e valores na tabela acessível, inclusive após a expansão, em tema claro e escuro. | Pendente | Pendente | Pendente |
| `/showcase/progress-circular` | Consultar o indicador em dois valores. | Nome e valor são anunciados e o estado indeterminado não inventa uma porcentagem. | Pendente | Pendente | Pendente |
| `/showcase/qty-stepper` | Aumentar e reduzir a quantidade até um limite. | O novo valor é anunciado e o limite não pode ser ultrapassado. | Pendente | Pendente | Pendente |
| `/showcase/report-viewer` | Percorrer os controles do relatório e trocar de página. | A página atual e as ações disponíveis são identificáveis. | Pendente | Pendente | Pendente |
| `/showcase/scheduler` | Mudar a data e consultar um compromisso. | Data, horário e assunto são anunciados no contexto correto. | Pendente | Pendente | Pendente |
| `/showcase/speech-to-text` | Verificar a interface com permissão de microfone negada. | A indisponibilidade é comunicada e o usuário pode continuar sem gravação. | Pendente | Pendente | Pendente |
| `/showcase/splitter` | Redimensionar um painel pelo teclado. | A divisória mantém o foco e comunica posição e orientação. | Pendente | Pendente | Pendente |
| `/showcase/workflow-designer` | Selecionar uma etapa e consultar suas conexões. | A etapa e os destinos podem ser identificados sem depender do desenho. | Pendente | Pendente | Pendente |

## Registro de uma execução

| Revisão | Rota | Ambiente e versões | Passos | Anúncio ou efeito observado | Resultado | Evidência |
| --- | --- | --- | --- | --- | --- | --- |

Registre os resultados por ambiente. Em caso de falha, vincule a correção e o teste de regressão antes de repetir o fluxo. Os relatórios automáticos do axe e de contraste permanecem separados dos resultados acima.

## Lote 106 · Conferência antes da avaliação humana

O [registro por rota](evidencias/evolucao/revisao-106.json) mantém as 21 avaliações abertas. Em 20 rotas foram verificadas 70 amostras de contraste nos temas claro e escuro. No DataGrid, foi verificado o vínculo dos cabeçalhos às células. Os três cenários de layout de cada rota passaram nas verificações de transbordamento, rótulos múltiplos e nomes genéricos.

O estado `pending` indica que a automação não confirma o anúncio pelo leitor de tela ou a interação por toque físico. As colunas acima devem refletir apenas resultados observados por uma pessoa no ambiente indicado.

## Lote 116 · Regressão com toque emulado

O [registro das 21 rotas](evidencias/evolucao/toque-116.json) compara a auditoria axe 4.10.3 antes e depois das correções, no Chromium a 360 px com toque emulado. A tabela de pessoas do DataFilter e as áreas de código do Splitter receberam nomes e foco sequencial. Para verificar a correção, use Tab e Shift+Tab, confirme o anúncio da região e percorra o conteúdo horizontalmente com as setas quando houver rolagem.

O CI verifica a lista completa de rotas, falhas de execução e violações. A emulação não confirma os gestos físicos nem a leitura por NVDA ou VoiceOver. Todas as avaliações humanas permanecem pendentes.

## Evidência complementar do Pivot

O axe classificou oito textos SVG como inconclusivos por tamanho ou fundo gráfico. A revisão automática
adicional de `scripts/check_text_contrast.py` examina todos os rótulos visíveis dos gráficos local e remoto
contra a superfície pintada. Em Chromium com Server a 1366 × 900, os 17 textos mediram 7,458:1 no
tema claro e 7,128:1 no escuro. O teste exige 4,5:1 em ambos. O registro em `requiresReview`
mantém a sinalização do axe e a verificação humana continua pendente.
