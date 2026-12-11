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
