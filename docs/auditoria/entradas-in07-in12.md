# Entradas IN07 a IN12

## Comportamento e decisões

A referência é `baee48e` (IN01 a IN06). O Playground permaneceu pausado. Não há alteração na recuperação de rascunhos nem parâmetro público novo.

| Lote | Antes | Depois e cobertura |
| --- | --- | --- |
| IN07 | Oito entradas inválidas provocavam publicação em bUnit. Em pt-BR, `12.34` virava 1234 e `1,234.56` virava 1,23456. | A conversão usa a cultura do campo, verifica cada grupo e rejeita notação exponencial. Os testes cobrem edição imediata, confirmação, restauração, valores anuláveis e colagem. |
| IN08 | A colagem com escala fixa extraía dígitos até de `abc123`. Passos e limites fracionários podiam arredondar inteiros. | Dígitos puros representam unidades mínimas. A colagem de valor com separadores exige substituição integral e escala correspondente. Edição negativa e exclusão nos dois lados da vírgula têm regressão nos três motores. |
| IN09 | Após digitar 1234 com duas casas, Ctrl+Z mantinha 12,34 em Chromium, Firefox e WebKit. | Na sequência testada, desfazer volta para 1,23 e refazer retorna a 12,34. Há cobertura para cancelamento, edição alternativa e colagem decorada. Campos comuns usam o histórico nativo. |
| IN10 | Uma mudança síncrona de foco podia transferir a confirmação ou o Enter ao campo seguinte. | Testes trocam o foco em beforeinput, input e change, conferindo destino, valor e contagem de confirmações. |
| IN11 | A montagem e 100 atualizações de valor provocavam 101 chamadas de numericAttach. | Uma chamada com opções estáveis. Alterações de escala e limite sobem o total para três. Testes confirmam um ValueChanged, uma notificação ao EditContext e uma validação. Uma mudança para desabilitado ou somente leitura invalida a escrita pendente. |
| IN12 | Em WebKit, 71,2% e 69,6% da altura do campo ficavam visíveis a 640 e 320 px de largura. | Correção localizada ao receber foco com recorte parcial. O teste exige pelo menos 99% de visibilidade, nome acessível, foco e axe no exemplo de duas casas. |

A cultura escolhida determina o significado de agrupamentos completos. Em pt-BR, `1.234` é um milhar válido. Não se tenta adivinhar a cultura de outra origem. Quem colava valores com separador estrangeiro ou expoente deve converter os dados para a cultura do campo antes da entrada. Em modo imediato, o último valor válido já publicado é preservado. A rejeição não introduz mensagem de validação adicional.

O histórico complementar de máscaras e valores com escala fixa existe somente durante a edição, limita cada campo a 50 passos e textos de até 4.096 unidades UTF-16, e é limpo ao perder foco ou desmontar. Senhas não entram nesse histórico. Testes de eventos sintéticos de colagem, substituição e arraste verificam os manipuladores, sem exercer a interface nativa de um gerenciador de senhas ou do Excel.

## Conversão em .NET 10 Release

Medições locais com um delegado para `OmniNumeric<decimal>.TryParse`, pt-BR. Cada execução usou três lotes de aquecimento e a mediana de onze lotes de 10 mil chamadas. Alocações por chamada via `GC.GetAllocatedBytesForCurrentThread`. Duas execuções por versão, na ordem base, atual, atual, base. Intervalos observados, sem extrapolar para latência de aplicação.

| Texto | Base (ms) | Atual (ms) | Bytes por chamada, base → atual |
| --- | ---: | ---: | ---: |
| 12,34 | 2,893–3,878 | 4,160–4,192 | 64 → 64 |
| 1.234,56 | 3,712–3,816 | 7,455–7,998 | 104 → 96 |
| 12.34 | 4,077–5,184 | 3,780–4,325 | 96 → 32 |
| 1,234.56 | 3,264–4,331 | 1,360–1,953 | 104 → 0 |

A primeira versão com divisão de grupos em strings consumiu 224 bytes por chamada para `1.234,56`. A leitura direta dos grupos reduziu para 96 bytes. A verificação estrita acrescenta tempo aos valores válidos. Para as duas últimas linhas, a versão atual recusa a entrada que antes era aceita com valor incorreto.

## Edição e descarte no navegador

Chrome 159.0.8154.107 em execução local, página sem rede, módulos reais e eventos sintéticos. Mediana de dez lotes de mil edições após dois aquecimentos alternando a ordem. A máquina também executava testes, portanto os tempos são indicativos. A medição não inclui latência de circuito ou renderização do Blazor.

| Editor | Base, ms por mil | Atual, ms por mil | Objetos vivos após descarte e GC, base → atual |
| --- | ---: | ---: | ---: |
| Máscara | 9,35 | 11,00 | 0/500 → 0/500 |
| Decimal com duas casas | 9,65 | 11,60 | 0/500 → 0/500 |

Na repetição final sem a matriz em paralelo, a máscara passou de 7,90 para 9,40 ms por mil e o decimal de 7,30 para 9,50 ms por mil. Novamente, nenhum dos 500 objetos por tipo ficou vivo após a coleta. O histórico adicional tem custo. Não se constatou ganho de velocidade de edição. A medição de retenção usa referências fracas após dois frames e coleta explícita pelo protocolo do Chromium. Não prova ausência de vazamentos em sessões prolongadas. Separadamente, um teste alterna 100 registros de máscara e decimal e verifica se os eventos param de atuar depois do descarte.

Para repetir a comparação, instale Playwright para Python e use um Chrome local. Omitir `--channel chrome` usa o Chromium do Playwright.

```console
python scripts/measure_input_edits.py --base baee48e --channel chrome
python scripts/measure_input_edits.py --base baee48e --channel chrome --fixed
```

## Homologação

Os 3.406 testes de componentes e unidade em Release passaram. As rodadas de navegador usam os componentes do showcase em Server e WebAssembly. As suítes se sobrepõem e não devem ser somadas.

Na primeira rodada com 60 cenários por combinação, o WebKit revelou o recorte vertical ao receber foco e o Firefox WebAssembly revelou uma corrida no teste de filtro de teclas, que procurava o campo durante a inicialização. A verificação do campo passou a ocorrer depois do sinal de navegação do host. O limite de cinco segundos para a interatividade foi preservado. No WebKit, alinhar pela borda mais próxima ainda deixava 98,97% do campo visível em uma largura. A correção final centraliza apenas ao detectar recorte parcial no foco visível.

Os testes de reflow usam larguras CSS de 640 e 320 pixels, equivalentes à largura disponível de uma janela de 1280 pixels com zoom de 200% e 400%. Não alteram o zoom nativo do navegador. A avaliação automatizada de acessibilidade não inclui leitores de tela, dispositivos físicos ou scanners reais.

### Resultado por etapa em Release

| Ambiente | Primeira rodada | Segunda rodada com regressões adicionais | Versão final após centralizar o foco |
| --- | --- | --- | --- |
| Server Chromium | 60/60 | 42/42 | 13/13 |
| Server Firefox | 60/60 | 41/42, timeout de navegação | 13/13 e repetição isolada 1/1 |
| Server WebKit | 58/60, recorte de foco | 41/42, recorte residual | 13/13 |
| WebAssembly Chromium | 60/60 | 24/24 | 5/5 |
| WebAssembly Firefox | 59/60, inicialização | 24/24 | 5/5 |

A única diferença de implementação entre a segunda e a última rodada foi o alinhamento vertical da rolagem. A última rodada Server executou InputReliabilityBrowserTests. Em WebAssembly foram repetidos os testes de largura, substituição externa e filtro de teclas. O timeout de navegação para a máscara ocorreu em Page.GotoAsync antes das asserções de composição. Na repetição isolada no Firefox Server, o teste passou em quatro segundos com o mesmo limite. A causa da intermitência de navegação não foi isolada.

Builds finais dos hosts e do projeto de testes de navegador sem avisos ou erros. A verificação de formatação C# retornou sucesso com aviso ao carregar o workspace. A única edição C# posterior foi a espera pelo sinal de navegação no teste de filtro de teclas.
