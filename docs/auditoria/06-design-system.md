# 06 · Sistema de design

O fundo creme, a escala de superfícies quentes, os raios discretos, a tipografia compacta e o âmbar estabelecem identidade reconhecível. O [conjunto de botões](evidencias/foco-buttons.jpg) distingue ação principal, secundária, destrutiva e link, sem exigir outro framework de CSS. Preservar essa hierarquia.

## Contrato de estilo

Camada | Evidência | Decisão
---|---|---
Primitivos | `Themes/_tokens.scss` usa OKLCH, sombras e variáveis de densidade, com substituições escuras nas linhas 126–131 | Manter valores primários e documentar combinações suportadas.
Semântica | `_components.scss` 856–859 mistura a própria cor de status com transparência e a reutiliza no texto | A07 pede pares explícitos de texto e superfície. Alterar o tom global de sucesso afetaria ícones e preenchimentos sem necessidade.
Componente | Seis arquivos isolados atendem DiffViewer, DocumentViewer, NotificationCenter, TransferQueue, MentionInput e RecurrenceEditor | Isolar detalhes internos. Manter tokens e variantes compartilhadas no tema para preservar cascata e customização.
Adaptação | Atributos de tema, acento e densidade são independentes. No escaneamento, a cor computada do body foi OKLCH 0,985/0,004/60 no claro e 0,17/0,008/60 no escuro | Cruzar tema com largura separadamente antes de atribuir diferença a um único fator.

Nos cinco SCSS há 96 nomes distintos de propriedades `--omni-*` declaradas literalmente, 94 ocorrências de z-index, 99 de !important, 51 de focus-visible, 22 de prefers-reduced-motion e uma de forced-colors. São contagens textuais, sujeitas a comentários e geração por Sass. O arquivo _components.scss tem 12.434 linhas. Não há evidência suficiente de colisão de camadas ou de necessidade de reescrever seletores.

## Evolução verificável

1. Catalogar pares de cor por função. Iniciar com texto pequeno, borda de controle, foco e seleção. Registrar o fundo efetivo após mistura e transparência.
2. Fixar exemplos de botão com e sem ícone, campo inválido, indicador de status e menu em 320, 768 e 1366 px. Manter o mesmo texto, densidade e acento ao alternar tema. Medir recorte de glifos, posição de ícones e foco com zoom.
3. Extrair um parcial Sass por família somente ao alterar a área, preservando ordem e seletores. Comparar CSS compilado, tamanho comprimido e imagens antes de avançar. Definir níveis de overlay a partir dos empilhamentos reais, sem renumerar todos os z-index.
4. Tratar mudanças de dimensões, nomes de tokens, contraste e densidade como alteração visual versionada. Conservar aliases por uma janela de migração quando o token sair da API pública.

## Contraprova com fatores separados

A [segunda rodada](evidencias/cruzamento.jsonl) inverteu os temas. Nas [600 observações](evidencias/rotas.csv) não houve overflow da raiz. A regra de região rolável apareceu em 125 de 150 páginas a 320 px contra oito a 1366 px em cada tema. Para contraste, claro e escuro tiveram respectivamente 140 e 139 páginas sinalizadas a 1366 px, contra 20 e 42 a 320 px. A navegação lateral oculta em largura pequena é uma explicação plausível para parte da diferença. Comparar nós equivalentes antes de atribuir causa ao tema.
