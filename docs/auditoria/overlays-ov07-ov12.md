# Sobreposições — OV07 a OV12

Referência funcional e de desempenho em OV06 (`d508e4af`). O [relatório de OV01 a OV06](overlays-ov01-ov06.md) registra o custo inicial das novas garantias de foco, ordem das camadas e descarte em relação a SL60. Os testes abaixo comparam as duas versões que já oferecem essas garantias. As medições não demonstram que o custo voltou ao nível de SL60.

## OV07 — investigação

Na primeira inspeção instrumentada no WebKit, a mediana de 50 ciclos foi de 51,5 ms dentro da rotina de posicionamento, 22,5 ms na etapa que inclui observação e foco e 22 ms na preparação. A mediana da chamada nativa de promoção ficou abaixo da resolução do cronômetro. Preservamos o popover manual para que um menu aberto dentro de outro popover continue acessível.

O [benchmark](../../scripts/benchmark_overlay.py) mantém a rodada de diagnóstico separada da cronometragem principal. No diagnóstico final, a promoção passou de antes do posicionamento para dentro dele. A coluna `show_included_ms` já está incluída na etapa correspondente. Nas linhas sem instrumentação, só o tempo total é medido. A remoção do elemento, o fechamento e a restauração do foco também entram no total.

## OV08 a OV10 — trabalho por evento

| Medida no DOM | OV06 | OV12 |
| --- | ---: | ---: |
| Leituras de retângulo do menu na abertura sem restrição vertical | 2 | 1 |
| Verificações de geometria do segundo item quando o primeiro recebe foco | 1 | 0 |
| Leituras do menu após 100 eventos de rolagem no mesmo quadro sem mudança de âncora | 2 | 0 |
| Mutações no atributo style nessa rolagem | 5 | 0 |
| Instâncias de ResizeObserver para um painel e um menu com a mesma âncora | 2 | 1 |

Os três motores produziram as mesmas contagens no DOM controlado. O primeiro item disponível recebe foco sem percorrer a geometria dos demais. Se houver redução de altura para caber na janela, a segunda leitura continua necessária. O último posicionamento pertence à entrada aberta e é liberado com ela. A rolagem ainda mede a âncora, a escala e a janela visual. Resize prevalece sobre scroll quando ambos chegam no mesmo quadro.

Os limites de tamanho são aplicados antes da exibição nativa. O primeiro teste dessa mudança falhou no Chromium a 125% de zoom. Enquanto o popover estava fechado, a escala calculada nele era 1. A abertura agora usa a escala herdada do pai e o zoom local. O observador compartilhado contabiliza cada proprietário de uma âncora, remove o alvo após o último fechamento e desconecta quando não há mais alvos.

## OV11 — retenção

O [ensaio de memória](../../scripts/measure_nested_overlays.py) usa Chromium, CDP e o módulo real. Após 50 ciclos de aquecimento por versão, cada ciclo cria um painel com botão e um menu em outra camada. Metade dos ciclos fecha explicitamente e a outra metade remove o DOM diretamente. Uma referência fraca por ciclo alterna entre menu e painel, cobrindo ambos os modos. Os pontos de controle aos 0, 500 e 1.000 ciclos aguardam dois quadros e solicitam coleta de lixo.

| Medida após 1.000 ciclos | OV06 | OV12 |
| --- | ---: | ---: |
| Elementos rastreados ainda alcançáveis | 0/1.000 | 0/1.000 |
| Nós no início → fim | 17 → 17 | 17 → 17 |
| Listeners no início → fim | 20 → 20 | 20 → 20 |
| Variação do heap JS após coleta | +130.736 bytes | +71.640 bytes |

Os [dados brutos](overlays-ov11.json) incluem os pontos intermediários. O heap também contém referências fracas do próprio ensaio e estruturas do motor. Uma execução por versão não permite afirmar redução permanente de memória, ausência de qualquer vazamento ou comportamento equivalente do heap .NET.

## OV12 — desempenho e regressão

[72 amostras](overlays-ov07-ov12.csv) em páginas locais com janela de 800 × 600, movimento reduzido, botão ancorado e dois itens. Por motor, seis pares com diagnóstico e outros seis sem instrumentação, alternando a ordem. Dez aquecimentos por página, espera de um quadro e 50 ciclos síncronos com recriação do nó. A tabela considera só as amostras sem instrumentação. A variação compara as medianas de cada versão.

| Motor | OV06 em ms por 50 ciclos | OV12 em ms por 50 ciclos | Variação | Mediana das razões por par |
| --- | ---: | ---: | ---: | ---: |
| WebKit | 216,00 | 204,00 | −5,6% | 0,974 |
| Chromium | 133,90 | 123,25 | −8,0% | 0,922 |
| Firefox | 116,00 | 103,50 | −10,8% | 0,884 |

Houve dispersão, inclusive uma amostra de 508 ms no Firefox. Os números descrevem esta máquina e não medem latência de rede, execução .NET ou apresentação de quadros. O ensaio manual rejeita uma mediana das razões OV12/OV06 superior a 1,15 em qualquer motor, pares ausentes, duplicados ou tempos inválidos. A margem local de 15% é um limite de investigação escolhido para acomodar ruído. A regressão automatizada em navegadores verifica comportamento e contagens determinísticas sem impor tempos absolutos ao CI.

Para reproduzir na raiz do repositório, usar Python com Playwright e os três navegadores instalados e ter o commit de referência no histórico local. Os dois primeiros comandos regravam os arquivos de resultados.

```sh
python -B scripts/benchmark_overlay.py
python -B scripts/measure_nested_overlays.py
python -B -m unittest discover -s scripts -p "test_*overlay*.py"
```

## Validação local

- 3.551 testes .NET aprovados em Release. Oito testes Python aprovados para medições e retenção.
- 44 casos em cada uma das cinco combinações, total de 220 execuções aprovadas. Blazor Server em Chromium, WebKit e Firefox e WebAssembly em Chromium e Firefox com publicação local sob `/Omni.Blazor/`. A publicação usou trimming sem a otimização opcional de wasm-tools.
- A primeira rodada Server em Chromium e WebKit falhou no carregamento dos módulos do host compilado antes das mudanças. O processo em execução bloqueou a cópia de DLLs na primeira tentativa de recompilação. Com o host encerrado ao final dos testes, uma compilação completa regenerou os manifestos e os arquivos estáticos sem erros nem avisos. Os três navegadores Server foram executados novamente sem alterar os tempos de espera.
- ApiCompat sem incompatibilidades com SL60. Nenhuma mudança no catálogo público, no Playground ou na superfície .NET da biblioteca em OV07 a OV12. Formatação do projeto de testes de navegador e verificações de segurança assíncrona, localização e tokens aprovadas.
