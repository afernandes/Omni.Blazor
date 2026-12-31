# Overlays OV37 a OV42

Referência em `22e8ffdc` (OV36, PR #215). A implementação da biblioteca está restrita ao módulo de overlays. A superfície pública e o Playground permanecem inalterados.

## Regressões

| Lote | Situação observada em OV36 | Verificação em OV42 |
| --- | --- | --- |
| OV37 | Escape podia chegar ao contêiner antes de dispensar a dica ancorada. | O primeiro Escape fecha a dica do elemento em foco. A repetição automática não fecha o nível anterior. O próximo Escape deliberado fecha o pai. |
| OV38 | O ensaio de mudança de dimensões já passava, mas faltava uma inscrição direta na mudança de orientação. | A rotação chama o reposicionamento existente. A simulação alterna entre uma área visual de 330 × 240 e outra de 440 × 156 com deslocamento e teclado aberto. |
| OV39 | O menu não permitia procurar comandos pelas primeiras letras. | Busca incremental em 700 ms, com acentos, repetição para percorrer opções, nomes acessíveis e exclusão de itens indisponíveis. Digitação em editores, teclas canceladas, modificadores e composição permanecem com o controle. |
| OV40 | As tentativas de foco aos 0, 75 e 250 ms podiam tirar o foco de outro campo. | Abertura bem-sucedida dispensa os temporizadores. Se o comando só ficar disponível depois, a nova tentativa respeita o campo que recebeu foco. |
| OV41 | Cada quadro de rolagem reatribuía os estilos da dica mesmo com posição estável. | Só aplica estilos se a referência, a escala, o lado ou a área visível mudar. A informação de posição vive na própria inscrição. |
| OV42 | Faltava validar a nova inscrição de orientação em aberturas concorrentes. | Em 25 ciclos de menu e dica simultâneos, um listener compartilhado no pico e nenhum após a remoção. As medições abaixo complementam essa verificação. |

Em WebAssembly com Chromium, seis dos sete cenários iniciais falharam na referência. O de rotação foi preventivo. Dois casos adicionais cobrem o editor dentro do menu e a ativação tardia de comandos. Durante o desenvolvimento, o primeiro detectou que a busca consumia uma tecla já destinada ao editor. A versão final inclui a correção.

## Como reproduzir

- Para medir o módulo isolado, execute `python -B scripts/measure_overlay_stability.py` na raiz com Playwright e Chromium instalados e a referência OV36 disponível no Git. O script reaproveita os cenários de OV36 e escreve arquivos de OV42.
- Para medir a aplicação, publique o projeto Forneria.Demo.Wasm nas duas revisões e prepare cada pasta wwwroot com `scripts/prepare_github_pages.py` sob `/Omni.Blazor`. Execute `python -B scripts/measure_showcase_menus.py <wwwroot-ov36> <wwwroot-ov42> <resultado.json> --cycles 1000`. O script serve os dois sites localmente, sem acessar o Playground.
- Os nove testes novos estão em `OverlayLifecycleBrowserTests`. O recorte ampliado inclui calendários, menus, notificações, diálogos, campos de edição, formulários e reconexão.

## Sessões reais no Showcase WebAssembly

O Chromium 160.0.8195.19 abriu e fechou o tooltip de publicação e navegou pelo submenu Compartilhar. A cada ciclo foram verificados o foco ao voltar e ao fechar, o vínculo ARIA da dica durante a exibição e a remoção do vínculo ao fechar. Não houve aumento líquido de nós DOM nem de listeners. Nenhuma das referências fracas a painéis rastreados permaneceu viva após a coleta nos marcos de medição.

| Crescimento do heap JavaScript em bytes | OV36 em 200 ciclos | OV42 em 200 ciclos | OV36 em 1.000 ciclos | OV42 em 1.000 ciclos |
| --- | ---: | ---: | ---: | ---: |
| Tooltip | 653.392 | 565.700 | 1.181.808 | 999.280 |
| Menu com navegação entre níveis | 1.046.300 | 1.051.356 | 1.740.572 | 1.730.060 |

Os ensaios de [200 ciclos](overlays-ov42-showcase.json) e [1.000 ciclos](overlays-ov42-showcase-long.json) são independentes. Na sessão mais longa de OV42, o heap do menu cresceu 1.343.340 bytes até o ciclo 500 e mais 386.720 até o ciclo 1.000. O ritmo diminuiu, mas não há demonstração de um platô. O heap inclui a instrumentação e a lista de referências fracas que cresce durante o teste. Os dados não isolam a causa da variação nem medem o heap gerenciado do .NET.

## Módulo isolado em Chromium

O [CSV](overlays-ov42-timings.csv) registra dez pares alternados. Os lotes de abertura incluem 50 ciclos após 20 de aquecimento, em viewport de 800 × 600 com zoom CSS de 125% e movimento reduzido. Na rolagem, o teste executa de forma síncrona o callback agendado para cada um dos 1.000 eventos, após 200 de aquecimento. Mede a execução JavaScript e as chamadas de atribuição de estilos, sem contabilizar a espera por um quadro real ou medir FPS.

| Mediana ou total indicado | OV36 | OV42 |
| --- | ---: | ---: |
| 1.000 eventos de rolagem com a dica parada | 6,35 ms | 2,70 ms |
| Reaplicações de estilo em 10.000 eventos | 10.000 | 0 |
| 50 aberturas de tooltip | 8,00 ms | 8,30 ms |
| 50 aberturas de popover | 4,70 ms | 4,90 ms |
| Dicas cortadas em 500 aberturas | 0 | 0 |

A mediana na rolagem diminuiu 57,5%. As medianas de abertura foram 0,006 ms maiores por tooltip e 0,004 ms maiores por popover. As amostras de abertura se sobrepõem e não permitem atribuir causalidade a essas pequenas diferenças. A otimização observada vale para a rolagem com posição estável.

Os [contadores de retenção](overlays-ov42-retention.json) foram coletados em três marcos por cenário. Para cada versão houve 5.000 ciclos por cenário de tooltip, popover e submenu, mais 1.000 de menu dentro de painel. Nenhum elemento rastreado sobreviveu à coleta. As diferenças finais de nós e listeners foram zero nos quatro cenários. No OV42 o heap JS cresceu respectivamente 205.016, 172.716, 137.540 e 70.292 bytes.

## Validação

- APICompat contra a DLL de OV36 sem incompatibilidade. 3.570 testes .NET e oito testes Python de overlays aprovados. Verificações assíncrona, de tokens e de localização concluídas. Formatação com código zero e aviso de carregamento da solução.
- Na primeira rodada, uma reconstrução de dependências deixou o host Release apontando para uma versão indisponível de `omni-overlay.ucl7936zr5.js`. Os resultados desse host foram descartados. A matriz final usou uma compilação otimizada isolada do Server e uma publicação WebAssembly atualizada. Os 98 testes de Server passaram em cada navegador (Chromium, Firefox e WebKit). Em WebAssembly, 95 passaram em Chromium e 95 em Firefox, com três dispensas de reconexão exclusivas de Server por navegador. Total de 484 aprovações, seis dispensas e zero falhas.
- O CI do PR #215 cobre apenas OV31 a OV36. A validação local usa WebAssembly sem as otimizações opcionais de wasm-tools. Teclado móvel e rotação foram simulados. Não houve teste físico com dispositivo ou leitor de tela.
- Após recompilar o host Release padrão sem erros nem avisos, o recorte dos nove casos novos passou e a repetição integral em Chromium e Firefox passou com 98/98 por navegador. Essas repetições não entram no total de 484.
