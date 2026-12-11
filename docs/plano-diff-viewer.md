# OmniDiffViewer — comparação dentro da linha

Plano aprovado para uma comparação de duas versões, somente leitura.

```mermaid
flowchart LR
    A[Antes e depois] --> B[Comparação por linhas]
    B --> C[Blocos entre linhas iguais]
    C --> D[Pareamento por semelhança em ordem]
    D --> E[Segmentos de palavras ou grafemas]
    E --> F[Linha unificada ou colunas alinhadas]
```

## Cálculo

Preservar os limites da comparação original. Usar um orçamento cumulativo separado para o refinamento, com retorno à apresentação por linha quando o limite for atingido. Preservar espaços, pontuação, linhas vazias e grafemas. Inserções e exclusões sem par continuam independentes.

## Apresentação

Manter a granularidade por linha como padrão compatível. Permitir palavras ou caracteres em ambos os layouts. Identificar a linha modificada, marcar remoções e inserções com texto codificado e manter os números originais. No modo unificado, renderizar cada segmento comum uma única vez.

## Showcase e aceite

Três exemplos editáveis: pedido, horário/SKU e código com inserção entre modificações. Verificar troca de granularidade e layout, múltiplas edições na mesma linha, Unicode, conteúdo HTML literal, limites e alinhamento.

## Revisão textual

```mermaid
flowchart LR
    A[Linhas originais] --> B[Chaves com as regras de espaços e caixa]
    B --> C[Alinhamento e pareamento opcional]
    C --> D[Segmentos com o texto original de cada versão]
    D --> E[Regiões recolhíveis com contexto]
```

Aplicar as regras de equivalência tanto ao alinhamento como ao destaque interno. Preservar o conteúdo das duas colunas e mostrar a grafia atual do contexto comum na visão unificada. Manter contíguas as linhas físicas e permitir que o leitor abra cada região sem alterações individualmente.

## Texto redistribuído

```mermaid
flowchart LR
    A[Texto original de cada versão] --> B[Tokens com a grafia e as quebras originais]
    B --> C[Comparação por palavras ou grafemas com separadores equivalentes]
    C --> D[Segmentos comuns e alterados nas duas versões]
    D --> E[Texto contínuo unificado ou lado a lado]
```

Na comparação contínua, ler uma quebra entre palavras e a indentação adjacente como um separador. O texto comum usa a formatação atual no modo unificado. O exemplo de retirada do pedido passa de duas para quatro linhas com uma única substituição de palavra.
