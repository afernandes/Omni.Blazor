# Lote 55 · Contraste de texto e novas prévias

Este lote parte do [PR 115](https://github.com/afernandes/Omni.Blazor/pull/115). O comparativo usa a mesma ferramenta nas duas publicações locais do WebAssembly.

## Contraste nos seis casos priorizados

O [inventário das medições](evidencias/evolucao/contraste-55.json) contém os valores mínimos por rota e tema. O script `scripts/check_text_contrast.py` procura até 12 alvos visíveis de cada seletor em Chromium com largura de 1.366 pixels. Lê a cor do texto, incluindo o preenchimento SVG ou o pseudo-elemento de placeholder, e converte a cor para sRGB. Para cada alvo compara a captura com uma segunda imagem sem os caracteres e identifica o fundo mais frequente sob os pixels alterados. A regressão exige relação de pelo menos 4,5 para o par de cores medido, antes do arredondamento.

A amostragem anterior incluía pixels das bordas suavizadas dos caracteres. Chart, Diagram e WorkflowDesigner conservaram suas cores após a conferência da cor declarada. O Gantt recebeu um fundo próprio sob o rótulo para isolá-lo do preenchimento de progresso. MentionInput passou a definir explicitamente a cor e a opacidade do placeholder. A indicação de estado em SpeechToText ganhou mais contraste no exemplo com gradiente.

O teste falha se não encontrar o elemento, se não houver pixels de texto identificáveis ou se a cor do texto for translúcida. O fundo dominante não representa todas as posições de um gradiente. A avaliação não cobre todas as combinações de cores personalizadas, estados de interação, leitores de tela ou dispositivos físicos. O protocolo do lote 50 permanece em aberto.

| Rota | Claro antes | Claro depois | Escuro antes | Escuro depois |
| --- | ---: | ---: | ---: | ---: |
| chart | 7,458 | 7,458 | 7,128 | 7,128 |
| diagram | 6,755 | 6,755 | 7,988 | 7,988 |
| gantt | 3,56 | 18,786 | 3,56 | 15,827 |
| mention-input | 4,608 | 7,458 | 3,863 | 7,128 |
| speech-to-text | 4,84 | 6,496 | 6,603 | 7,634 |
| workflow-designer | 6,755 | 6,755 | 7,988 | 7,988 |

## Auditoria de regressão

O axe 4.10.3 não confirmou violações nas 134 rotas a 1.366 pixels nem nas 52 prévias diretas a 640 pixels. O [inventário de revisão](evidencias/evolucao/revisao-55.json) mantém 21 rotas com verificações inconclusivas. A medição independente do contraste não altera o resultado original do axe e não substitui a avaliação com tecnologia assistiva.

## Playground

Das 219 entradas do catálogo, 52 têm prévia direta e 167 oferecem a demonstração sob demanda. Há 21 exemplos com arquivos compilados. As seis novas prévias usam exemplos locais e incluem arquivos Razor e C# compilados. No Calendar, selecione uma data e desabilite fins de semana. No TimePicker, mostre os segundos e navegue pelos campos de hora, minuto e segundo. Os rótulos apontam para os inputs correspondentes. No ColorPicker, altere Value e restaure a amostra. Em Barcode e QRCode, altere o conteúdo e o nome acessível. Em Sparkline, habilite os marcadores de todos os pontos.

No calendário, datas de meses vizinhos usam estilo itálico e fundo distinto em vez de opacidade reduzida. A prévia de código de barras limita a largura ao espaço disponível e deixa a altura acompanhar o SVG. No seletor de horário, cada rótulo é associado ao input da sua unidade, mesmo com os segundos ocultos.

A [matriz do editor](evidencias/evolucao/playground-55.json) contabiliza os membros exibidos e os controles automáticos de cada prévia direta. O exemplo completo usa os valores iniciais e o trecho editável reflete os campos do editor.
