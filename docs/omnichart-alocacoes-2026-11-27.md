# Alocações do OmniChart com tabela acessível

O CSS isolado do gráfico acrescentava um atributo de escopo em cada elemento Razor da tabela. Com 10.000 pontos, a inspeção contou 50.011 atributos nos descendentes de `details`. As sete regras passaram ao tema compartilhado com o prefixo `.omni-chart`. A tabela continua presente no primeiro render, com todas as linhas.

Na escala vertical, o cálculo agora percorre os valores uma vez e só calcula os totais por categoria quando há séries empilhadas. Antes, criava uma lista de extremos e filtrava as séries a cada categoria, mesmo para uma linha simples. Nos gráficos de linha e área, a projeção verifica primeiro a próxima categoria esperada. Quando a ordem diverge, a busca original preserva a posição de categorias repetidas ou fora de ordem.

## Render em Release com bUnit

A referência histórica é o commit `bccda65` com a mesma tabela. Antes e depois designam o checkout antes da otimização e a versão final. O estágio intermediário contém apenas a mudança de CSS. Cada processo renderizou os quatro tamanhos, em ordem crescente, com nove amostras por tamanho. Descartamos as duas primeiras de cada grupo. A referência tem dois processos e o checkout anterior e o estágio intermediário têm seis cada, em ordem balanceada. A versão final foi executada em mais seis processos, após as alterações no cálculo do gráfico. Cada célula apresenta as medianas de tempo e bytes alocados no processo durante o render. Os dados e o contexto foram criados antes de iniciar a medição.

| Pontos | Referência (ms / MiB) | Antes (ms / MiB) | Depois (ms / MiB) |
|---:|---:|---:|---:|
| 10 | 2,27 / 0,24 | 2,21 / 0,27 | 0,95 / 0,23 |
| 100 | 2,85 / 0,44 | 3,26 / 0,51 | 1,30 / 0,40 |
| 1000 | 30,42 / 2,16 | 19,84 / 2,51 | 4,22 / 1,77 |
| 10000 | 265,74 / 18,33 | 289,29 / 23,36 | 46,16 / 14,39 |

## Variação entre processos

Medianas de alocação com 10.000 pontos, em MiB, na ordem de cada série de execuções.

- Referência — 18,33, 18,33.
- Antes — 23,36, 23,36, 23,36, 43,49, 43,49, 23,36.
- Apenas CSS — 26,04, 15,91, 15,91, 26,04, 26,04, 26,04.
- Final — 14,39, 14,39, 14,39, 14,39, 14,39, 14,39.

As medições usam Stopwatch e GC.GetTotalAllocatedBytes(true). O contador inclui o processo inteiro. A dispersão entre processos limita a precisão do efeito individual da mudança. Tempo de pintura, memória retida e pico de memória do navegador exigem outras medições.

## Equivalência e acessibilidade

Em todas as amostras, a contagem de linhas e o SHA-256 do HTML da tabela coincidiram entre todas as versões para cada tamanho. A normalização removeu apenas o identificador de escopo CSS. No showcase WASM publicado em Release e servido localmente, o Chromium comparou as versões anterior e otimizada. Coincidiram o SVG normalizado, a árvore acessível da tabela, legenda, cabeçalhos de linha e coluna, valores e estilos verificados nos temas claro e escuro. Enter abriu e fechou os dados e Tab seguiu para fora da tabela. A suíte da biblioteca passou em 2.523 testes.
