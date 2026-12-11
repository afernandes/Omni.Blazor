# OmniChart no navegador com 10.000 pontos

O host de medição WASM foi publicado em Release com trimming e servido por HTTP local. Cada publicação usou o binário da biblioteca da rodada correspondente do benchmark anterior e os recursos estáticos da respectiva publicação do showcase. O host mínimo monta um único OmniChart em resposta a um clique. Os dados já estão preparados quando a medição começa. A carga é uma série de linha com o título Receita, categorias de 0 a 9999 e valor igual ao resto da divisão do índice por 100. O componente usa seus parâmetros padrão, inclusive a tabela acessível habilitada e recolhida.

## Resultados

Medianas de oito processos independentes por versão, após um piloto descartado por versão.

| Medida | Antes | Depois | Variação |
|---|---:|---:|---:|
| Clique até a apresentação (ms) | 2.394,9 | 566,7 | -76,3% |
| Clique até o fim do primeiro Paint (ms) | 2.384,9 | 555,6 | -76,7% |
| Memória residente antes do clique (MiB) | 169,4 | 171,2 | 1,1% |
| Pico de memória residente (MiB) | 274,7 | 270,6 | -1,5% |
| Aumento até o pico residente (MiB) | 106,4 | 99,4 | -6,6% |
| Pico de memória privada comprometida (MiB) | 237,8 | 225,1 | -5,3% |

## Pintura

O marco inicial é a captura do evento de clique na página já interativa. O Chrome DevTools Protocol registra a montagem do SVG e das 10.000 linhas e o primeiro evento Paint subsequente na thread principal do mesmo renderer. A API Event Timing fornece a duração do clique até a apresentação do quadro, arredondada pelo navegador em passos de 8 ms. O cálculo desconta o intervalo entre o início do evento e a captura do clique. A apresentação variou de 2.239,0 a 3.253,8 ms antes e de 399,1 a 885,7 ms depois. A métrica exclui download e inicialização do WASM.

## Memória

Um processo Python externo leu o working set residente e os bytes privados comprometidos do renderer no Windows, com esperas de 5 ms entre leituras. O PID foi confirmado pelo marco de clique no trace. A janela começa no clique e termina na apresentação do quadro. A linha de base usa a última leitura anterior ao clique. O aumento até o pico é calculado por execução antes da mediana. A publicação anterior apresentou picos residentes de 271,6 a 283,5 MiB e a final de 265,8 a 278,7 MiB. A amostragem pode perder picos breves. O escopo é a aba durante a interação, excluindo os processos de GPU e do navegador principal. Bytes privados incluem memória comprometida fora do working set.

## Equivalência e ambiente

As 16 execuções produziram o mesmo SHA-256 do HTML de details após remover o atributo de escopo CSS gerado pelo Razor: `2d4dcd9006c753de37a141c9e2f4ceb782d64b69d9dd4dc4ccb1c8b7681a3f41`. Também coincidiu a geometria do caminho SVG verificado. Em cada execução foram conferidos as quatro células de cada linha, os valores esperados, o cabeçalho de linha, os quatro cabeçalhos de coluna e a legenda. A tabela abriu com Enter e foi localizada por papel e nome acessíveis. Essa inspeção ocorreu após a janela de memória.

Chromium headless 151.0.7922.34 via Playwright, Windows 11 Pro 10.0.26300, Intel Core i7-12700H, viewport 1280 × 900 e escala 1. A ordem foi antes, depois, depois, antes, repetida quatro vezes. Cada execução iniciou um navegador novo, com o mesmo host de teste e sem limitação artificial de CPU.

| SHA-256 | Antes | Depois |
|---|---|---|
| DLL da biblioteca | `293172f469a30f939c3b774d0e341bee17150504bb8fa76f252792d5be7022f4` | `0969e04ebb224bc54845feaaf7ab8d12862285b9956d92c4c8883a8c53660a3f` |
| Biblioteca publicada em WASM | `fa369707534a9c6e74d68dff78720ee29fae308e35248324a3a5ea83e30e3fc7` | `6048770cfbda1bb8d607526f98f66f1ec9e2fbcf12d6606afe44df9afb78399b` |
