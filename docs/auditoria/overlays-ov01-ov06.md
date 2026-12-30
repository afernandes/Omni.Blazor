# Sobreposições — OV01 a OV06

A referência é SL60 (`6f0435ff`). A auditoria cobre os mecanismos compartilhados por diálogos, menus, painéis flutuantes, gavetas e tooltips. O Playground permanece pausado.

## Comportamento por lote

| Lote | Problema reproduzido | Correção e evidência |
| --- | --- | --- |
| OV01 | O teste de colisão encontrava o popover de origem sobre o item do menu. O tooltip já podia ficar acima do menu. | O menu usa um popover manual nos navegadores compatíveis. O item recebe o clique e um tooltip aberto depois fica acima dele. A posição no DOM não muda. |
| OV02 | O foco voltava ao diálogo, um clique no menu podia fechar o popover de origem e Escape podia acionar o pai. | O portal reconhece o acionador. Clique interno, composição de texto e Escape preservam a camada pai. O teste exige apenas o callback do menu para Escape e confirma que um clique realmente externo ainda é comunicado. |
| OV03 | Em uma janela de 800 × 600 com zoom CSS de 125%, o menu largo ocupava 1.750 px. O deslocamento horizontal após mover o acionador era de −220 px. | No Chromium, a largura passou a 792 px e o deslocamento a 0 px. O teste também abre por coordenadas no canto inferior direito. Os limites usam a janela visual e acompanham rolagem e mudanças de tamanho. |
| OV04 | Fechar o diálogo filho deixava o foco sem destino quando o acionador estava desabilitado, inerte ou removido. O teste recuperou o foco em 0 de 3 casos. | A camada modal remanescente oferece um destino válido se o controle não puder receber foco. Foram 3 de 3 casos no Chromium, WebKit e Firefox. A regra respeita o painel não modal. |
| OV05 | Em 100 aberturas, metade com fechamento explícito, 50 observadores ainda estavam registrados após a remoção dos elementos. Um clique posterior ainda acionava o menu removido. | A observação compartilhada desconecta registros órfãos, inclusive de calendários. Após um quadro, os testes encontraram zero observadores pendentes e zero chamadas tardias. Uma referência fraca ao último acionador permite devolver o foco quando a decisão do servidor chega depois da remoção. |
| OV06 | No Showcase, Escape retornava ao botão de ações em 0 das 6 combinações de mouse ou Enter com três navegadores. Abertura por teclado também podia resultar em coordenadas próximas à origem. | O botão usa `OpenAnchored`. O clique direito mantém o modo por coordenadas. Os 6 casos no Server passaram, inclusive com navegação pela tecla End. A lógica da página foi separada do markup. |

## Integração, foco e acessibilidade

Os cenários de baixo nível de `OverlayLifecycleBrowserTests` usam o módulo real sobre um DOM controlado. As medições de registros contam chamadas de observação e desconexão, sem estimar bytes de heap. Os fluxos do Showcase exercitam componentes Blazor, incluindo os formulários do DataGrid, o Drawer e os tooltips dos seletores de data.

Na primeira rodada, o fluxo de cadastro do DataGridForm falhou no WebKit ao aguardar confirmação e no Firefox ao verificar o foco. Ambos passaram isoladamente sem alterar os tempos de espera. Um teste controlado reproduziu outro risco diretamente relacionado ao foco. Com movimento reduzido e o portal inicialmente invisível, Escape antes da primeira pintura falhou nos três navegadores. O menu agora fica fora do layout até a abertura e recebe foco já na primeira medição. A regressão exige que a primeira tecla funcione de imediato. Não foi possível atribuir as duas falhas iniciais exclusivamente a essa causa.

O axe-core identificou `scrollable-region-focusable` na área principal do exemplo de Drawer persistente. A 360 px de largura, o conteúdo tinha 203 px dentro de uma coluna de 165 px. O ajuste de texto, espaçamento e ordem de tabulação é local ao exemplo. O contrato padrão do OmniMain foi preservado.


Após a correção, o conteúdo cabe nos 165 px disponíveis e o teste usa Tab e PageDown. O axe-core 4.10.3 não apontou violações em dez verificações da publicação local (desktop e celular emulado para cada uma das cinco rotas). A auditoria de contraste no Server registrou 2.874 medições sem achados, exclusões ou fundos complexos nas páginas de ContextMenu, Popover, Tooltip, Dialog e Drawer persistente. O resultado se limita aos estados exercitados. Não houve homologação manual com leitor de tela ou aparelho físico.

## Desempenho do menu

Medianas em milissegundos para 50 ciclos síncronos de abertura, leitura de geometria e fechamento. Cada navegador executou seis pares SL60/OV06 em ordem alternada, com dez ciclos de aquecimento por amostra, pausa de um quadro e cronômetro via `performance.now()`. As páginas locais usaram o CSS e o módulo ES reais, movimento reduzido, janela de 800 × 600, um botão fixo em (100, 100) com `aria-controls` e dois itens de menu. A medição exclui rede, renderização .NET e espera pela próxima pintura.

A primeira rodada reutilizou o nó. SL60 deixava o elemento visível ao fechar nesse cenário. A segunda criou um novo nó por ciclo, focou o botão e removeu o menu antes de chamar o fechamento. Como houve sobreposição com outras verificações locais, a terceira repetiu essa montagem após o término do formatador.

| Navegador | [Mesmo nó](overlays-ov01-ov06.csv) SL60 → OV06 | [Remontagem](overlays-ov01-ov06-remount.csv) SL60 → OV06 | [Remontagem sem build](overlays-ov01-ov06-isolado.csv) SL60 → OV06 | Acréscimo por ciclo na última rodada |
| --- | ---: | ---: | ---: | ---: |
| Chromium | 24,95 → 83,05 | 30,40 → 81,55 | 31,40 → 110,00 | +1,57 ms |
| Firefox | 43,00 → 233,00 | 93,50 → 346,50 | 69,00 → 265,00 | +3,92 ms |
| WebKit | 136,00 → 212,00 | 142,00 → 316,50 | 110,50 → 411,50 | +6,02 ms |

Há regressão de custo nos três motores. O foco final voltou ao acionador nas 108 amostras. O teste inclui a promoção à camada superior, o ajuste ao espaço disponível, o foco e a gestão de observadores em conjunto. Ele não atribui o custo a uma operação específica nem mede a latência percebida pelo usuário. O próximo passo recomendado é separar os custos de estilo, layout e foco no WebKit, mantendo os testes de interação imediata.

## Regressão e compatibilidade

- 3.551 testes .NET aprovados em Release.
- 195 execuções aprovadas de 39 cenários por ambiente. Server em Chromium, Firefox e WebKit (38 cenários e uma execução complementar do Drawer por navegador). WebAssembly publicado localmente sob `/Omni.Blazor/` em Chromium e Firefox (39 por navegador).
- ApiCompat entre a DLL de SL60 e a de OV06 sem incompatibilidades. Os 3.330 parâmetros do catálogo mantêm tipo, categoria, obrigatoriedade e valor padrão. Os manifestos regenerados permaneceram idênticos após normalização das quebras de linha.
- Verificações de segurança assíncrona, localização, tokens e rotas do catálogo executadas. O `dotnet format` dos arquivos C# alterados terminou com código zero e um aviso de carregamento da solução.
