# Lotes 57 a 62 · Seleção, dados e acessibilidade no Playground

O [resumo](evidencias/evolucao/resumo-62.json) registra 58 prévias diretas e 161 demonstrações sob demanda para 219 componentes. Há 27 exemplos com arquivos Razor e C# compilados. A [matriz por componente](evidencias/evolucao/playground-62.json) distingue os 732 editores automáticos dos 1.114 membros exibidos. As interações especializadas aparecem em coluna própria e não são somadas aos controles automáticos. A matriz verifica presença e tipo dos campos. A execução de cada combinação de parâmetros permanece fora da cobertura.

## 57 · Revisão das 21 rotas

A [revisão complementar](evidencias/evolucao/revisao-62.json) usa o inventário do lote 55. Em Chromium com largura de 1.366 pixels, o script executa novamente a regra indicada pelo axe 4.10.3 e mede os elementos que a própria ferramenta identificou como inconclusivos.

- Em 19 rotas, 66 elementos receberam medições nos temas claro e escuro. As 132 amostras ficaram acima de 4,5 para 1. O menor resultado foi 5,556 para 1. Em Parallax, o título usava opacidade de 80%. A remoção da transparência permitiu medir 14,98 para 1 nos dois temas.
- No DataGrid, cada cabeçalho renderizado da tabela de 100 colunas tinha uma célula com texto, referência ao cabeçalho e índice de coluna correspondente. Os testes de janela virtual cobrem também o deslocamento horizontal.
- No Scheduler, o axe registrou a regra de contraste sem indicar um nó. As [oito amostras dos títulos](evidencias/evolucao/titulos-agenda-62.json) foram escolhidas separadamente. O mínimo foi 15,827 para 1. A origem do resultado inconclusivo permanece indeterminada.

A medição usa o fundo dominante sob os caracteres, com as limitações descritas no [lote 55](55-contraste-previas.md). Os resultados originais do axe ficam preservados. O relatório de 134 rotas não registrou violações confirmadas. As 21 rotas continuam identificadas para revisão humana.

## 58 e 59 · Prévias e exemplos

| Componente | Experimento |
| --- | --- |
| ListBox | Selecione Recife, compare o valor com o trecho e restaure. |
| MultiListBox | Selecione Recife e Manaus e confira a coleção. |
| RadioGroup | Selecione uma opção, habilite ReadOnly e tente mudar com as setas. |
| PivotGrid | Oculte os totais por coluna e compare com a tabela inicial. |
| Timeline | Troque a orientação e observe a posição dos eventos. |
| DiffViewer | Edite o texto final e alterne entre comparação em linha e lado a lado. |

## 60 · Coleções e eventos

Em Sparkline, aplique de 2 a 32 números separados por ponto e vírgula. O editor aceita ponto ou vírgula decimal. Em PivotGrid, edite de 0 a 9.999 unidades por cidade e canal. O trecho e a prévia mantêm a última coleção válida quando um valor é rejeitado. Os exemplos compilados permanecem no estado inicial.

Em Button e nos sete seletores de cidade, o histórico mantém as cinco últimas notificações. Limpar, restaurar ou mudar de componente descarta as entradas. Os dados ficam somente na instância do Playground.

## 61 · Teclado e tecnologia assistiva

As listas simples e múltiplas associam o foco visual à opção ativa por `aria-activedescendant`. Em leitura, a navegação continua disponível e a seleção fica protegida. Em RadioGroup, a opção selecionada continua focável. A regressão verifica a desativação das alternativas e o retorno à edição.

Os testes exercitam Home, End, Enter, Tab e setas, inspecionam a árvore de acessibilidade e usam zoom CSS de 200% e 400%. Em 44 rotas, a verificação de layout usou toque emulado, cores forçadas e larguras de 640 e 320 pixels, incluindo direção RTL a 320 pixels. A [verificação de zoom nativo](evidencias/evolucao/zoom-62.json) executou o Chromium completo em perfil temporário. Uma extensão local sem permissões extras aplicou zoom de 200% e 400% em uma janela de 1.280 pixels. As seis prévias novas e o Sparkline mantiveram a página sem rolagem horizontal nas larguras resultantes de 640 e 320 pixels. A medição verifica a largura do documento. Conteúdo com rolagem própria, como tabelas, ainda requer inspeção visual.

O protocolo de [homologação manual do lote 50](48-54-acessibilidade-playground.md) segue aberto. Falta validar anúncios de leitores de tela reais e uso em dispositivo físico.

## 62 · Critérios de regressão

O workflow de comparação visual gera `pending.json`, `playground.coverage.json`, `summary.json` e as evidências de contraste e layout. O CI sinaliza novas combinações de rota e regra inconclusiva, violações confirmadas, redução das contagens protegidas, perda de exemplos e remoção de editores por componente. A medição de contraste rejeita alvos sem amostra válida. A revisão humana permanece identificada como pendente.

Para reproduzir o resumo após as etapas de auditoria do workflow, execute `python scripts/showcase_summary.py artifacts/visual`. Confira mudanças de cobertura no DOM publicado e revise cada nova pendência antes de atualizar as referências versionadas.
