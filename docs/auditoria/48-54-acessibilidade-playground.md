# Contraste, grades virtuais e Playground

Os lotes partem do [PR 114](https://github.com/afernandes/Omni.Blazor/pull/114). Os resultados abaixo pertencem à evolução posterior ao PR.

## 48 · Amostras de contraste

O [relatório de contraste](evidencias/evolucao/contraste-48.json) cobre as 20 rotas do inventário anterior. Em Chromium a 1.366 px, o script identifica os elementos inconclusivos do axe em tema claro e mede esses mesmos elementos nos temas claro e escuro. Cada posição de `tags` corresponde à mesma posição em `light` e `dark`. Quando o axe não indica um nó no Scheduler, o script procura datas do mês adjacente na visão mensal e preserva a contagem original em `axeNodes`.

O método compara duas capturas da mesma região, com e sem a pintura dos caracteres. Calcula o percentil 95 das relações de luminância dos pixels alterados. Antialiasing, conteúdo dinâmico e elementos sobrepostos podem interferir. Um valor nulo significa que não houve uma comparação válida. As amostras orientam a inspeção visual e não autorizam encerrar uma verificação de contraste. Verifique também foco e hover.

Foram coletadas 68 amostras em cada tema. Dos 68 alvos, 66 vieram do axe e dois foram selecionados na agenda. Priorize a conferência de Gantt e MentionInput nos dois temas e de Chart, Diagram, SpeechToText e WorkflowDesigner no tema claro. Esses seis exemplos tiveram pelo menos uma amostra abaixo de 4,5. O percentil de pixels renderizados não equivale à relação entre cores especificadas pelo autor.

No Playground, a prévia mensal do Scheduler permitiu reproduzir um problema de contraste nos dias de meses vizinhos. O tema agora usa o token de texto secundário sem a opacidade adicional. Depois da mudança, os dois alvos da agenda apresentaram 6,76 no tema claro e 7,99 no escuro pelo método de amostragem. O DateRangePicker recupera o texto localizado quando o placeholder fica em branco.

## 49 · Grades virtuais

As células referenciam os cabeçalhos de coluna da mesma grade pelo atributo `headers`. A posição de uma linha de dados considera os cabeçalhos agrupados e a linha de filtros. O teste `Scroll_BothAxes_PreservesHeaderReferencesAndRowPositions` percorre a grade de estoque e a planilha, verifica as associações e retorna à origem. Na rodada focada, o axe ainda pediu avaliação de `th-has-data-cells` no DataGrid. Na planilha a regra deixou de aparecer entre as inconclusivas. A presença dos vínculos no DOM não confirma o anúncio por um leitor de tela.

## 50 · Homologação assistiva em aberto

Use o [protocolo de revisão](34-45-evolucao.md#protocolo-de-revisão-de-acessibilidade) e registre versão do navegador, sistema e tecnologia assistiva, sequência de ações, anúncio observado e resultado. Preserve resultados por dispositivo.

| Ambiente | Ação e resultado esperado | Estado |
| --- | --- | --- |
| Windows com NVDA | Em /showcase/datagrid, navegue até a loja 51, role as linhas e volte ao início. Confira posição e anúncio do cabeçalho correspondente à célula. | Pendente |
| macOS com VoiceOver | Em /showcase/spreadsheet, atravesse a janela de colunas, edite uma célula e valide o retorno do foco com o novo valor. | Pendente |
| Dispositivo de toque | Em /showcase/playground, abra os seletores de datas, envie e corrija um formulário e altere o mês na agenda. Verifique alvos adjacentes e retorno do foco. | Pendente |
| Zoom real | A 200% e 400%, percorra os campos, abra as listas e confira se o foco e os botões de confirmação permanecem alcançáveis. | Pendente |

## 51 e 52 · Nove prévias novas

Há 46 prévias diretas e 173 demonstrações sob demanda. DatePicker, DateRangePicker, Numeric, MaskedTextBox e EntityPicker permitem testar entradas com dados locais. DataGridForm, Scheduler, Tree e TreeGrid incluem contatos, agenda ou hierarquia de cidades. Restaurar recria o estado da amostra. As propriedades simples também alimentam o trecho Razor. Somente as propriedades conectadas à prévia alteram o componente ao vivo.

## 53 · Exemplos compilados

O painel de exemplos inclui os arquivos Razor, o código C# e os modelos necessários para as nove novas prévias e as seis do lote 47. Os 15 exemplos são compilados pelo projeto de demonstração e seus fontes são incorporados como recursos. O botão de cópia por arquivo usa esses recursos. O exemplo completo conserva os valores iniciais. O trecho Razor abaixo do editor acompanha as alterações.

## 54 · Cobertura dos parâmetros

Dos 907 membros listados, 593 têm controles automáticos e 314 ficam na categoria de código complementar. A [matriz por componente](evidencias/evolucao/playground-54.json) compara o manifesto com a API e os controles efetivamente renderizados nas 46 prévias diretas. A verificação considera nome, categoria e tipo de controle. Ela detecta ausências, duplicações e divergências. Os membros que exigem código, incluindo eventos e templates, ficam identificados. A contagem de editores automáticos não mede a execução de todos os comportamentos ou combinações de valores.

Execute o fluxo [Visual regression](../../.github/workflows/visual.yml) para reproduzir a coleta e a comparação com o catálogo. As regressões funcionais estão em `GridWindowBrowserTests`, `PlaygroundBrowserTests` e `OmniDateRangePickerTests`.
