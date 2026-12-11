# Retorno de foco do diálogo e benchmark do gráfico

A correção foi validada no showcase WASM publicado em Release com trimming, servido localmente em `/Omni.Blazor/`. Na abertura por teclado, o host preserva o acionador da ativação antes de exibir o modal. No fechamento, libera a contenção do foco e restaura o controle antes de remover o diálogo da árvore de acessibilidade.

O Orca 43.1, com Chromium 156 no Debian 12, executou três ciclos independentes. Em cada ciclo, Enter abriu o diálogo e Escape o fechou. A escuta do evento de foco registrou o botão “Confirmar simples” enquanto o diálogo ainda estava no DOM. O mesmo botão continuava ativo dois segundos após o fechamento. A fala do Orca consta no pacote de evidências.

O teste do CI reproduz a mudança intermediária de foco observada durante o clique, verifica o foco inicial no diálogo e exige o retorno ao acionador antes da remoção do modal. Ele falhou na publicação anterior e passou na corrigida. Passaram os 8 casos da classe de testes de Pages e os 2.523 testes da biblioteca.

## Comparação com tabela equivalente

Em uma cópia isolada do commit `bccda65`, foram acrescentados o bloco Razor da tabela acessível atual, seu parâmetro habilitado e os textos de apresentação necessários. Os dados, a configuração do gráfico e o harness bUnit são idênticos. A medição termina após o render, antes da inspeção do HTML. A contagem de linhas e o SHA-256 do HTML de `details.omni-chart-data` coincidiram em todas as amostras do mesmo tamanho, após remover somente o identificador de escopo CSS gerado pelo build.

Cada valor é a mediana de 14 amostras por versão e tamanho. A ordem das execuções foi atual, base, base, atual, descartando as duas primeiras amostras de cada execução. Os bytes alocados foram medidos no processo.

| Pontos | Base (ms) | Base (MiB) | Atual (ms) | Atual (MiB) |
|---:|---:|---:|---:|---:|
| 100 | 2.05 | 0.44 | 2.65 | 0.51 |
| 1000 | 17.92 | 2.16 | 17.27 | 2.51 |
| 10000 | 230.92 | 18.33 | 189.45 | 23.36 |

Os resultados medem o render em bUnit. O tempo de pintura pelo navegador é uma métrica distinta.
