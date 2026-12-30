# Diálogos — OV13 a OV18

Base de comparação em OV12 (`0707379b`). Nesta versão a biblioteca expõe `DialogService` e `OmniDialogHost`. Não foi criado um segundo componente modal. O Playground ficou fora do escopo.

## Contrato de abertura e fechamento

| Lote | Antes | Depois |
| --- | --- | --- |
| OV13 | O painel lateral descartava Width, Height, Style e ShowMask. Confirm e Alert criavam opções fixas. | O painel usa as opções de estilo e pode ocultar a máscara. Prompts respeitam dimensões, cabeçalho, classe, estilo, Escape e CanClose. A largura padrão continua em 400 px. |
| OV14 | CanClose não participava das solicitações da interface. | X, Escape, máscara e ações de prompt aguardam a decisão. Solicitações sobrepostas ao mesmo proprietário consultam a função uma vez. Um veto ou uma falha permite tentar novamente. Uma decisão tardia não fecha um substituto nem um filho em primeiro plano. |
| OV15 | O modal central não oferecia controles de janela. | Draggable, Resizable e Maximizable são opções independentes e desligadas por padrão. A barra de título pode ser arrastada, o canto redimensiona e o botão de maximização restaura as dimensões anteriores. As setas nos controles ajustam 12 px por vez, ou 1 px com Shift. |
| OV16 | Uma camada transparente recebia cliques que deveriam chegar à máscara. O posicionamento dependia da janela de layout. | Apenas o painel intercepta o ponteiro. O contêiner acompanha os limites da janela visual. O corpo pode rolar para manter o campo focado visível. |
| OV17 | Um botão oculto podia impedir o acionamento do botão padrão visível. Um diálogo sem título não tinha nome acessível. | Enter e Escape procuram ações disponíveis. Diálogos sem título recebem um nome localizado e podem conter foco mesmo sem controles. |

As quatro regressões iniciais de OV13 e OV14 falharam em OV12. Elas cobrem a apresentação lateral, as configurações do prompt, o veto e a substituição durante a espera. A suíte também cobre falha seguida de nova tentativa, abertura de filho, opções desligadas e nome acessível.

`CanClose` protege pedidos da interface. Chamadas explícitas a `Close` e `CloseSide` continuam imediatas e preservam o resultado passado pelo aplicativo. Substituir o painel lateral ou descartar o serviço resolve as tarefas pendentes conforme o contrato anterior. Confirmações e alertas continuam a ignorar clique externo para evitar descarte acidental. Ocultar a máscara não transforma o painel lateral em janela não modal.

## Uso opcional

```csharp
var result = await Dialog.OpenAsync<ClienteFormDialog>("Novo cliente", options: new DialogOptions
{
    Width = "640px",
    Draggable = true,
    Resizable = true,
    Maximizable = true
});
```

O exemplo funcional fica em `/showcase/dialog`, no botão **Modal com formulário**. Movimento e maximização precisam da barra de título. As legendas dos controles foram incluídas nos recursos em português e inglês.

## Interação e área útil

No [ensaio de DOM controlado](dialogs-ov13-ov18.json) a 320 × 480, foi usado um modal de 900 × 800 com dois botões padrão, o primeiro oculto. Em Chromium, WebKit e Firefox a máscara passou de 0/3 para 3/3 acertos em (1, 1). Enter passou de 0/3 para 3/3 ativações do botão visível. A borda direita passou de 194–197 px para 308 px, deixando 12 px de margem. O ensaio mede a área clicável e a seleção da ação, sem estimar latência de rede.

Nos fluxos com o formulário real, reduzir a área de 360 × 740 para 320 × 300 simulou a ocupação de espaço pelo teclado. A primeira rodada no Chromium encontrou uma transição que adiava o ajuste de largura e a rolagem do campo focado mesmo com movimento reduzido. A geometria passou a ser aplicada sem transição. Os testes cobrem arraste, setas, maximização, restauração, clique externo, foco e fechamento por toque. A redução de área e o toque foram emulados. Não houve homologação com teclado virtual nativo em dispositivo físico ou leitor de tela.

## OV18 — regressões, ativação tardia e retenção

Na validação inicial com Server e WebKit, a linha de contato do DataGridForm não apareceu após salvar em duas execuções amplas. O caso passou isoladamente. O rastreamento mostrou que o preenchimento podia começar antes do foco inicial da camada. Uma regressão controlada confirmou que `setupOverlay` tardio podia retirar o foco do segundo campo e perder a seleção. Agora preserva o campo que já está em edição. O teste de cadastro exige que o campo Tipo receba o foco inicial antes do preenchimento. A verificação da linha salva e os tempos de espera originais foram mantidos. Não foi possível provar que essa disputa de foco era a causa exclusiva dos dois timeouts.

A matriz final passou nas 245 execuções, com 49 casos por ambiente. São 3 ambientes Server (Chromium, Firefox, WebKit) e 2 WebAssembly (Chromium e Firefox). A publicação local do WebAssembly usa trimming e o caminho de projeto `/Omni.Blazor/`, sem o workload opcional wasm-tools.

- 3.559 testes .NET em Release e oito testes Python do conjunto de métricas de overlays aprovados.
- ApiCompat comparou a DLL atual com a base binária SL60 sem encontrar incompatibilidades. O catálogo regenerado frente a OV12 preservou os 3.330 parâmetros. As novas propriedades de configuração são aditivas e não são parâmetros Razor.
- Verificações de segurança assíncrona, localização, tokens e formatação aprovadas. O formatador da solução avisou sobre o carregamento do workspace e saiu com código zero. A verificação final do projeto de testes de navegador passou sem avisos.
- O teste de desmontagem repete 100 vezes a montagem de uma janela, agenda resize e encerra a camada antes do quadro seguinte. Verifica que o elemento não volta a receber dimensões ou maximização após o descarte.

Para reproduzir a medição de tempo e retenção, execute `python -B scripts/measure_dialog_lifecycle.py` na raiz do repositório com Playwright, Chromium e o histórico da revisão de referência disponíveis. O script usa o módulo JS e CSS de cada revisão em uma página local controlada e regrava os arquivos de resultados. Os tempos não incluem rede, renderização .NET ou espera pela pintura. Cada ciclo valida foco inicial e retorno ao acionador.

### Tempo no Chromium

[40 amostras](dialogs-ov18-timings.csv) em dez pares por configuração, com ordem alternada e 50 aquecimentos por página. O modo padrão omite os três botões de gerenciamento de janela. O modo com controles usa o mesmo markup nas duas revisões, mas OV12 não o tornava interativo.

| DOM controlado | OV12, mediana de 100 ciclos | OV18, mediana de 100 ciclos | Acréscimo por ciclo |
| --- | ---: | ---: | ---: |
| Padrão | 147,35 ms | 169,15 ms | 0,218 ms (+14,8%) |
| Com controles | 182,80 ms | 188,85 ms | 0,061 ms (+3,3%) |

O custo aumentou nas duas configurações. As amostras individuais tiveram dispersão (129,2–216,7 ms no modo padrão e 130,1–282,2 ms com controles). Não se deve atribuir o custo a um único recurso sem isolar a leitura de geometria, a atualização da janela visual e os listeners. A próxima otimização recomendada é investigar a medição inicial no modo padrão.

### Retenção no Chromium

O [ensaio de retenção](dialogs-ov18-retention.json) faz 50 aquecimentos e dez blocos de 100 ciclos com os controles no DOM, disparando resize antes do fechamento. O Chromium executa coleta de lixo forçada nos pontos 0, 500 e 1.000. Essa rodada inclui o rastreamento de referências fracas e não entra nas medianas pareadas.

| Indicador | OV12 | OV18 |
| --- | ---: | ---: |
| Modais ainda alcançáveis ao final | 0/1.000 | 0/1.000 |
| Nós DOM | 17 → 17 | 17 → 17 |
| Listeners | 20 → 20 | 20 → 20 |
| Variação do heap JS | +64.392 bytes | +81.496 bytes |

O aumento do heap inclui estruturas do motor e as próprias referências fracas do ensaio. As medições não demonstram ausência de vazamentos em outros fluxos ou no heap gerenciado.
