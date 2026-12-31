# Overlays OV31 a OV36

Referência de comparação em `1821fa56` (OV30). As mudanças ficam na biblioteca, no Showcase, nos testes e na auditoria. O Playground permanece pausado.

## Comportamento e regressões

| Lote | Antes | Depois e verificação |
| --- | --- | --- |
| OV31 | Tooltip cortado no canto inferior direito sob zoom de 125%. | O posicionamento usa a área visível, ajusta as coordenadas pelo zoom e escolhe o lado com mais espaço. O teste `Open_BottomRightTooltipOV31` verifica limites e afastamento do ponteiro. |
| OV32 | O serviço por coordenadas não acompanhava a troca de identidade de uma linha. | `TooltipService.OpenAnchored(ElementReference, string)` acompanha remoção e troca de `data-omni-tooltip-key`. Os testes `Recycle_DisabledAnchorOV32` e `Focus_DisabledTooltipOV32` cobrem Escape, reciclagem, preservação de descrições ARIA e abertura posterior. |
| OV33 | Crescimento assíncrono sem evento de janela podia deixar o conteúdo fora da área disponível. | O observador de tamanho agenda reposicionamento. `Resize_AsyncNestedPanelOV33` e `Escape_GrowingNestedPopoverOV33` exercitam tamanho, Escape por nível e retorno do foco. |
| OV34 | O menu de contexto oferecia comandos em um único nível. | `ContextMenuItem.Children` permite navegar no mesmo painel. Uma coleção não vazia abre o nível filho em vez de executar a ação do pai. Testes cobrem teclado LTR e RTL, toque em tela estreita, retorno e execução da ação. |
| OV35 | Uma transição residual de 0,01 ms podia exibir a posição inicial incorreta com movimento reduzido. | A geometria é aplicada sem transição. Testes verificam tema claro com animação, escuro com movimento reduzido e axe no tooltip aberto. |
| OV36 | Faltava uma comparação repetível dos novos fluxos. | Medição de tempo, recorte e retenção no Chromium com os mesmos cenários nas duas versões. |

Os três testes iniciais de OV31, OV32 e OV33 falharam na referência em Chromium. Na primeira matriz ampliada, o WebKit revelou duas intermitências. Um popover fechado ainda podia receber Escape enquanto aguardava a desinscrição no Server. O submenu também podia perder o foco entre a atualização do DOM e a chamada seguinte do servidor. A seleção agora ignora o popover fechado e o menu com filhos restaura o foco na atualização do nível. O teste `Escape_ClosedNestedTriggerOV33` simula a desinscrição atrasada.

Para conteúdo virtualizado, atribua uma chave estável por registro ao elemento âncora. Se o mesmo nó for reutilizado sem mudança da chave, a identidade dos dados não pode ser inferida. O exemplo do Showcase usa um invólucro focalizável para o controle desabilitado.

## Medições

Execute `python -B scripts/measure_overlay_edges.py` na raiz com Python, Playwright, Chromium e o commit de referência disponíveis. O script usa os arquivos CSS e JS da referência e da árvore atual. São 20 ciclos de aquecimento e dez pares alternados de 50 ciclos, com viewport de 800 × 600, zoom CSS de 125% e movimento reduzido. O tempo inclui criação, abertura, leitura de geometria e remoção no DOM. É um ensaio sintético local, sem transporte do Blazor Server.

| Indicador | OV30 | OV36 |
| --- | ---: | ---: |
| Tooltips cortados no cenário de borda | 500/500 | 0/500 |
| Mediana por 50 tooltips | 7,50 ms | 8,80 ms |
| Mediana por 50 popovers | 17,55 ms | 6,25 ms |

A correção das colisões acrescentou 0,026 ms por tooltip (+17,3%). Os popovers consumiram 64,4% menos tempo nessa amostra. O teste de tempo força a leitura inicial da geometria e não mede a duração completa da interação ou de animações. [Dados por par](overlays-ov36-timings.csv).

### Retenção

Cada cenário tem 1.000 ciclos por versão. Após coleta forçada, nos marcos de 500 e 1.000 ciclos não restaram elementos rastreados vivos. A variação final foi de zero nós DOM e zero listeners em todos os cenários. O heap JS variou conforme a tabela, em bytes entre o aquecimento e o último marco.

| Cenário | OV30 | OV36 |
| --- | ---: | ---: |
| Tooltip com troca de chave | +99.596 | +116.852 |
| Popover | +85.484 | +87.120 |
| Troca de nível do menu | +50.116 | +51.176 |
| Menu dentro de painel | +71.640 | +70.060 |

Na referência, os estímulos de reciclagem e troca de nível são aplicados ao mesmo DOM sem os novos observadores. O resultado não exclui retenção em sessões longas ou no heap .NET. [Amostras e contadores](overlays-ov36-retention.json).

## Validação final

- APICompat contra a DLL de OV30 sem quebra detectada. As duas adições públicas são opcionais. O gerador de manifesto não alterou os parâmetros de componentes.
- 3.570 testes .NET e 8 testes Python de overlays passaram. Verificações de segurança assíncrona, tokens e localização passaram. O formatador retornou código zero com aviso durante o carregamento do workspace.
- No recorte de regressão de navegador, Server teve 89 aprovações em cada um de Chromium, Firefox e WebKit. WebAssembly publicado localmente teve 86 em Chromium e 86 em Firefox. As três verificações de reconexão por navegador são exclusivas de Server. Total de 439 aprovações, seis dispensas e nenhuma falha.
- Em separado, cinco execuções WebKit dos três casos de Escape e retorno por toque passaram (15/15).
- O WebAssembly local foi publicado sem as otimizações opcionais de `wasm-tools`. Toque foi emulado. Não houve homologação em aparelho físico ou com leitor de tela. O CI do PR #214 cobre OV25 a OV30.
