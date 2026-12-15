# Lote 123 · Navegação no Playground

Os 15 componentes de Navigation têm prévia direta. O [relatório do editor](evidencias/evolucao/playground-123.json) reúne 158 prévias em 219 componentes, 2.392 membros e 1.567 controles automáticos. Há 127 exemplos compiláveis. As 61 demonstrações sob demanda estão agrupadas por categoria no [resumo](evidencias/evolucao/resumo-123.json).

## Roteiro de regressão

| Componente | Experimento | Resultado esperado |
| --- | --- | --- |
| Step | Edite o título e o conteúdo da segunda etapa. Ative e desative Disabled, avance e volte. | O cabeçalho acompanha a edição. Disabled bloqueia a seleção pelo indicador. A navegação atualiza o conteúdo e o histórico. |
| GlobalSearch | Digite “atalhos” e substitua por “etapas”. Use Enter e depois Escape. Ative NavigateOnSelect e pesquise novamente. | A busca usa destinos locais. O resultado mais recente prevalece. Escape limpa a busca e mantém o foco. A navegação só ocorre quando habilitada. |
| Hotkey | Pressione Shift+F8 e troque Combo para Shift+F7. Desative, reative e troque de componente. | O histórico identifica a tecla. A combinação antiga, a desativada e a de uma prévia descartada deixam de interceptar o teclado. |
| ExitPrompt | Simule uma edição e tente ir para etapas. Cancele, repita e confirme. Experimente também o diálogo nativo, salvar e restaurar. | Cancelar preserva a edição. Confirmar abre a página de etapas. Salvar, restaurar ou trocar de componente remove a proteção da demonstração. |

O atalho vale na página enquanto a prévia está ativa. Os editores de Key e Combo oferecem combinações predefinidas. Combo tem prioridade sobre Key e Modifiers. A demonstração de saída começa sem alterações pendentes e não persiste dados.

## Evidências

A auditoria do Playground verificou 158 prévias e 25 estados. As [216 medições de zoom](evidencias/evolucao/zoom-123.json) a 200% e 400% ficaram sem estouro horizontal. A avaliação automática não substitui a [homologação assistiva humana](95-homologacao-assistiva.md).

O [PR #128](https://github.com/afernandes/Omni.Blazor/pull/128) integrou o lote 122 na revisão `6339f8a`. O lote 123 foi desenvolvido em paralelo.

Passaram 2.705 testes da biblioteca, 37 dos scripts e 126 testes por configuração (Server com Chromium e WebAssembly com Chromium, Firefox e WebKit), totalizando 504 execuções de navegador sem falhas na rodada final. O teste da etapa aguarda a reativação do indicador. O cenário de saída verifica a devolução do foco após cancelar e valida a URL e o título após confirmar. A formatação passou com aviso de carregamento do workspace.

A varredura axe não registrou violações nas 134 rotas nem nas 21 rotas com toque emulado. A revisão de layout cobriu 44 rotas. As 21 rotas sinalizadas para avaliação humana continuam pendentes.
