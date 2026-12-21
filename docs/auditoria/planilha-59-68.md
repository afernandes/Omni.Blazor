# OmniSpreadsheet — lotes 59 a 68

A [consolidação das grades](consolidacao-grids.md) identificou lacunas de configuração em relação à planilha do Radzen. A página `/showcase/spreadsheet` agora permite testar as quatro opções públicas. Os padrões mantêm as barras visíveis, a edição disponível e o redimensionamento desativado.

| Lote | Comportamento | Verificação |
|---|---|---|
| 59 | `ReadOnly` bloqueia os comandos de escrita, histórico, F2 e colagem. Navegação e cópia permanecem disponíveis. | Ativar durante a edição e tentar usar um callback capturado antes do bloqueio. |
| 60 | `ShowToolbar` e `ShowFormulaBar` são independentes. O seletor de aba pertence à barra de ferramentas. | Renderizar as quatro combinações e restaurar a seleção após reexibir a barra. |
| 61 | `Protect`, `ProtectRow`, `ProtectColumn` e `ProtectRange` são cumulativos. | Tentar editar, formatar ou desfazer uma mesclagem que afeta uma região bloqueada. |
| 62 | `SetValidation` aceita listas, limites decimais e datas ISO, mensagem própria e opção de campos vazios. A validação usa o texto original. | Rejeitar um lote com data inválida sem salvar as demais células. Alterar o validador invalida o histórico de valores. |
| 63 | `SetConditionalClass` combina regras regionais com a classe global. | Mudar o sinal de uma fórmula e desfazer, conferindo as classes resultantes. |
| 64 | `AllowResizing` habilita arraste e ajuste por coluna. A altura é uniforme por aba para manter a virtualização. | Medir a coluna antes e depois do ajuste, testar linhas com quebras e limitar dimensões. |
| 65 | A transferência interna usa uma fotografia do intervalo da aba. Copiar desloca referências relativas. Recortar preserva as fórmulas originais e limpa a origem na mesma operação de colagem. | Verificar sobreposição, origem modificada, destino protegido, desfazer e preenchimento a partir de origem protegida. |
| 66 | `IFERROR`, `COUNTA`, `COUNTBLANK`, `PRODUCT`, `INT`, `SIGN`, `LOWER`, `UPPER` e `TRIM`. Buscas sem correspondência retornam `#N/A`. | Verificar alternativas não executadas, aspas escapadas, dependências, referências inválidas e ciclos. |
| 67 | XLSX preserva dimensões, altura padrão, larguras individuais, formatos básicos em células preenchidas e mesclagens horizontais. | Reabrir o arquivo e conferir com openpyxl. A amostra retornou 0,25, formato 0.00%, B2:D2, altura de 45 pontos e largura 24 na coluna C. |
| 68 | Regressão integrada em componentes, pacotes e navegadores. | Ver resultados abaixo. |

## Limites de uso

- Somente leitura controla o componente. O aplicativo continua responsável por autorizar e validar a gravação no servidor. Os bloqueios de edição da aba também se aplicam à API de dados.
- A área de transferência interna dura até a troca de aba ou de permissão. Atalhos do sistema usam texto tabulado. A transferência de fórmulas da barra não altera referências de outras células que apontam para a origem.
- A planilha esparsa suporta 10.000 células armazenadas. Seleções de cópia e preenchimento respeitam esse limite. A altura é entre 32 e 240 px e a largura entre 48 e 720 px. O ajuste estima as dimensões a partir dos caracteres, sem medir glifos.
- XLSX é intercâmbio de dados. Fórmulas são exportadas como resultados e fórmulas externas são lidas pelo valor em cache. Regras de validação, proteções, CSS, formatos personalizados e mesclagens verticais não são reconstruídos. Conversões entre largura de caracteres e pixels são aproximadas.

## Medições locais

O [ensaio de cópia](evidencias/planilha-68.cs) usa um console .NET 10 em Release com referência ao projeto Omni.Blazor.Spreadsheet. Cria uma aba com capacidade de um milhão de linhas e 100 colunas, popula 5.000 células e mede copiar, validar, colar e desfazer sem interface. Após cinco aquecimentos, 30 amostras deram mediana de 4,54 ms, P95 de 6,49 ms e 2.208.720 bytes alocados na thread por ciclo em média. Esta carga atinge 10.000 endereços usados durante a colagem. Não representa o custo de renderizar um milhão de linhas.

## Resultado local

- 3.233 testes .NET passaram sem falhas ou casos ignorados. As descobertas Python em `scripts` e `scripts/tests` aprovaram 49 e 29 testes, respectivamente.
- Builds Release de Server e WebAssembly sem erros ou avisos. ApiCompat não encontrou quebras na DLL da planilha contra 0.13.0. O gerador atualizou o manifesto. As verificações de localização, tokens e segurança assíncrona passaram. A verificação de formatação passou após normalização dos finais de linha da chave de tradução gerada, com aviso de carregamento da solução.
- Sete cenários em cada combinação de Chromium, Firefox e WebKit com Server e WebAssembly, totalizando 42 aprovações após reexecuções. Abrangem edição, permissões, barras, transferência, redimensionamento, validação, rolagem, tabela de API, axe e toque emulado. No primeiro ensaio WebKit, o clique atingiu a primeira linha durante a rolagem. Os testes agora aguardam estabilidade e verificam a célula sob o ponteiro antes de clicar. Os dois testes ajustados passaram nos seis ambientes. Nenhum teste com dispositivo físico ou leitor de tela foi realizado.
