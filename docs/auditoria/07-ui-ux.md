# 07 · UI e experiência de uso

## O que foi visto

[Botões no desktop](evidencias/foco-buttons.jpg) e [na largura de 320 px](evidencias/compacto-buttons.jpg) mostram agrupamentos claros e quebra do tamanho extra grande para outra linha. O botão com ícone e a ação de baixar conservam rótulos. O destaque do botão principal continua legível na captura escura. Uma captura não mede contraste em todos os estados.

[Abas estreitas após Enter](evidencias/compacto-tabs.jpg) mostram Histórico com contorno âmbar e conteúdo correspondente. A terceira aba fica parcialmente visível. Em [desktop](evidencias/foco-tabs.jpg), a comparação permite distinguir restrição de largura e seleção. Há pista parcial de continuidade, porém o usuário que tenta avançar com seta permanece na primeira aba. A03 deve manter o item focado visível por rolagem local ao navegar. Não comprimir todos os rótulos para forçar encaixe.

O [divisor estreito](evidencias/compacto-splitter.jpg) permite comparar uma lateral curta com o painel principal. A barra visual é discreta e existe uma ação separada de ocultar. Verificar área clicável efetiva antes de concluir que o alvo é pequeno. A02 afeta o anúncio da posição independentemente da largura. [Avaliação](evidencias/compacto-slider-rating.jpg) e [progresso](evidencias/compacto-progress-circular.jpg) documentam a amostra visual de A04 e A05.

## Leitura do showcase

Em 320 px, a barra superior ainda mostra “Components” e “Get started” em inglês com texto da página em português. O segundo link ocupa duas linhas. No [grid](evidencias/datagrid320.jpg) a introdução ocupa quase toda a primeira tela. No [formulário](evidencias/formfield320.jpg) e [diálogo](evidencias/dialog320.jpg), comparar o tempo até alcançar o exemplo. Propor link local “Ir para exemplo” e verificar se o foco chega à demonstração. Medir tempo de descoberta com usuários antes de mudar a ordem editorial.

Em 300 leituras, a largura do documento nunca excedeu a viewport. Isso não resolve a navegação das regiões internas A08. A largura de 320 px testa reflow horizontal, sem simular zoom real, teclado virtual aberto ou toque físico.

## Jornadas prioritárias

Jornada | Risco para o usuário | Validação de saída
---|---|---
Edição em modal com seleção remota | Resposta velha fecha a lista ou Escape fecha dois níveis | Atrasar duas respostas, inverter entrega, remover o item, pressionar Escape duas vezes e conferir foco a cada etapa.
Tabela densa em terminal compartilhado | Filtro reaparece em outro contexto ou gravação não persiste | Separar chaves por usuário, simular cota cheia e recarregar. Mostrar indisponibilidade sem descartar edição.
Formulário longo e erro no fim | Nome antigo associa erro ao registro anterior | Executar A01, mover foco ao primeiro erro e verificar anúncio uma vez.
Ações repetidas | Envio duplicado durante operação | Enter seguido de toque durante Loading. Contar callbacks e validar idempotência também no servidor.

As jornadas são critérios propostos. Os screenshots cobrem exemplos específicos e não homologam esses fluxos compostos.

## Contraprova com fatores separados

A [segunda rodada](evidencias/cruzamento.jsonl) inverteu os temas. Nas [600 observações](evidencias/rotas.csv) não houve overflow da raiz. A regra de região rolável apareceu em 125 de 150 páginas a 320 px contra oito a 1366 px em cada tema. Para contraste, claro e escuro tiveram respectivamente 140 e 139 páginas sinalizadas a 1366 px, contra 20 e 42 a 320 px. A navegação lateral oculta em largura pequena é uma explicação plausível para parte da diferença. Comparar nós equivalentes antes de atribuir causa ao tema.
