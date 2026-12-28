# Auditoria dos campos de entrada — IN01 a IN06

O escopo inclui os editores de texto, texto multilinha, máscara e número, a navegação entre campos e o retorno ao primeiro erro no DataForm. As alterações preservam o contrato de vínculo de cada componente. O Playground permanece pausado.

## IN01 — foco, seleção e confirmação

| Componente | Publicação do valor | Seleção e confirmação |
| --- | --- | --- |
| OmniTextBox | A cada entrada por padrão. Com Immediate desligado, mantém a edição local até confirmar. | Seleção nativa. Expõe OnKeyDown e OnBlur. |
| OmniTextArea | A cada entrada. | Enter insere uma quebra de linha. |
| OmniMaskedTextBox | A cada entrada confirmada pela composição. KeepMask controla a presença de separadores no modelo. | A máscara reposiciona o cursor conforme os caracteres aceitos. |
| OmniNumeric | Na confirmação por padrão. Com Immediate ligado, publica valores interpretáveis dentro dos limites. | Enter confirma o texto, as setas alteram o valor e a perda de foco aplica a apresentação. |

Os quatro editores permitem chamar `await editor.FocusAsync()` por referência após renderizar. O foco é aplicado ao elemento editável, inclusive quando há prefixos e botões. A chamada não solicita a seleção de todo o texto. O teste [InputFocusTests](../../test/Omni.Blazor.Tests/Components/Inputs/InputFocusTests.cs) confere os quatro destinos de foco no interop.

## IN02 — precisão e edição numérica

- O formato padrão usa o arredondamento de ponto médio para o par mais próximo. Com duas casas, 1,005 é exibido como 1,00 e 1,015 como 1,02. O modelo decimal conserva os dígitos originais. Um Format explícito continua tendo precedência.
- Alterações de Decimals, Format e cultura atualizam a apresentação mesmo quando o valor não mudou. O componente não publica uma alteração de valor só por mudar a apresentação.
- Um campo inteiro rejeita frações na confirmação, inclusive com Immediate desligado. Antes, a conversão podia arredondar uma entrada não inteira. Uma entrada inválida preserva o valor anterior.
- Com Wrap e ambos os limites definidos, ultrapassar um limite leva diretamente ao limite oposto. Por exemplo, a faixa de 0 a 1 com incremento de 0,25 não permite o valor 1,25.
- A tecla decimal do teclado numérico considera o trecho selecionado, respeita cancelamento por beforeinput, protege campos somente leitura e dispara input uma vez. No modo de escala automática, o próprio campo posiciona o separador.

O controle trata a entrada e a apresentação. A política de arredondamento de totais e a conciliação de centavos da operação permanecem sob responsabilidade da aplicação.

## IN03 — máscaras

A classificação de letras e dígitos do navegador acompanha as categorias de char.IsLetter e char.IsDigit usadas na biblioteca. São processadas unidades UTF-16, sem garantia para letras fora do plano básico. A regressão usa letras acentuadas e dígitos de largura completa. A composição por IME permanece protegida.

Na máscara 999.999.999-99, apagar para trás logo após um ponto remove o dígito anterior. Delete logo antes do ponto remove o dígito seguinte. O sufixo permanece e o cursor acompanha a edição. Os testes também cobrem substituição parcial e colagem decorada com KeepMask.

## IN04 — teclado

O deslocamento virtual segue primeiro os índices de tabulação positivos e depois a ordem natural entre os campos elegíveis. Índices negativos ficam fora da sequência. O teste compara o percurso com Tab e Shift+Tab físicos no mesmo escopo. O teclado virtual continua circulando entre os campos do escopo. Não há interceptação global de Tab ou de Enter.

No OmniNumeric, falhas de callbacks da aplicação durante Enter voltam a ser observáveis. A desconexão do circuito e o descarte do componente têm tratamento específico.

## IN05 — recuperação de erros

A busca automática do DataForm percorre os campos uma vez. Ignora campos invisíveis, desabilitados ou somente leitura e mantém as mensagens no resumo. Quando não existe destino editável, retorna false. Na recuperação automática, centraliza o editor sem animação e permite que o navegador complete a rolagem ao receber foco. A navegação solicitada explicitamente mantém a rolagem suave.

Se o formulário for descartado ou o contexto de edição mudar durante a rolagem, a operação anterior não deve mover o foco. A regressão simula a troca de modelo e o descarte enquanto o interop está pendente.

## IN06 — integração, acessibilidade e tempo de edição

O [teste de integração](../../test/Omni.Blazor.BrowserTests/InputReliabilityBrowserTests.cs) verifica o separador do teclado numérico e o formulário da rota `/showcase/data-form`. Em 1280 × 900 e 390 × 480, submete o formulário vazio, exige que o campo de nome receba foco e esteja na área visível, confere o nome acessível, corrige o valor, submete novamente e executa axe na seção. A navegação por teclado foi simulada no navegador. O ensaio não valida leitores de tela ou teclados físicos específicos.

No WebKit, o foco podia chegar ao editor enquanto ele permanecia fora da tela. A regressão de visibilidade cobre a mudança para rolagem imediata na recuperação automática. Os testes de máscara aguardam o registro do manipulador antes de alterar a seleção ou simular a área de transferência.

### Custo de edição da máscara

Para repetir, instale o Playwright para Python e execute a partir da raiz com Chrome disponível.

```powershell
python scripts/measure_input_edits.py --base 2523aab --channel chrome
```

O [script](../../scripts/measure_input_edits.py) fornece os módulos locais para uma página isolada, alterna a ordem das versões, descarta dois aquecimentos e calcula a mediana de dez lotes. Cada lote simula mil entradas de onze dígitos, verifica o texto e a posição do cursor. A medição não inclui rede, renderização Blazor, dispositivo físico ou latência de interação de ponta a ponta.

| Comparação no Chrome 159.0.8154.107 | Base 2523aab | Alteração |
| --- | ---: | ---: |
| Classificação Unicode em todos os caracteres | 6,20 ms | 7,45 ms |
| Caminho direto para ASCII e classificação Unicode para os demais | 5,55 ms | 5,10 ms |
| Repetição final após os testes de navegador | 4,00 ms | 4,35 ms |

A medição inicial motivou manter o caminho direto para ASCII. A variação da própria base limita a interpretação de diferenças pequenas. O teste de correção com letras acentuadas e dígitos de largura completa complementa a medição com entradas ASCII.

Na repetição final, o custo adicional foi de 0,35 ms por mil edições. O sinal da diferença variou entre as duas medições da versão final. Não há evidência de ganho consistente de velocidade.

## Validação final local

A suíte Omni.Blazor.Tests passou em Release com 3.383 casos. Os builds de Server, WebAssembly e testes de navegador em Release terminaram sem avisos nem erros. A verificação de espaços em branco, os controles de localização e os tokens passaram. O formatador informou avisos ao carregar o workspace. A regeneração do manifesto não alterou os arquivos de catálogo.

| Host e configuração | Motores | Cenários aprovados por motor |
| --- | --- | ---: |
| Server Debug, suíte ampliada | Chromium, Firefox, WebKit | 57 |
| Server Release, regressões focadas | Chromium, Firefox, WebKit | 11 |
| WebAssembly Release, entradas e formulários | Chromium, Firefox | 37 |
| WebAssembly Debug, teclado virtual | Chromium, Firefox | 31 |

Os conjuntos se sobrepõem. Não somar os números como testes distintos. A reconexão de circuito do teclado foi ignorada apenas na rodada WebAssembly Debug porque requer Server. A suíte ampliada inicial do WebKit que usou arquivos JavaScript diferentes dos compilados foi descartada. A matriz acima corresponde à execução após recompilar os hosts e sincronizar os testes de máscara com o registro dos eventos.
