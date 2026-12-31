# Notificações e confirmações • OV25 a OV30

Base OV24 em `a7cfb03e`. Os avisos transitórios usam `NotificationService` e `OmniNotificationHost`. A caixa de entrada `OmniNotificationCenter` é independente. O exemplo **Solicitar revisão** em `/showcase/notification` usa uma confirmação simulada, sem envio real. O Playground permanece pausado.

## Resultados funcionais

| Lote | Antes | Depois |
| --- | --- | --- |
| OV25 | Cada modificação copiava duas listas. Mudar a posição não atualizava avisos existentes. | Cada visão é materializada na primeira leitura e continua estável após mudanças. Uma troca de posição efetiva atualiza a pilha uma vez. |
| OV26 | O tempo de leitura corria durante foco e passagem do ponteiro. | A contagem e a animação pausam enquanto houver foco ou ponteiro. Ao sair, o serviço retoma o saldo da ocorrência. Desmontar o host libera a pausa. A expiração anterior não remove uma ocorrência retomada. |
| OV27 | O botão de fechar não identificava o aviso e faltava um botão nativo para a ação. | A ação aceita Enter e espaço. O nome de fechar inclui o resumo ou detalhe disponível. O status tem anúncio educado e atômico. Erros usam o anúncio imediato implícito de alert para evitar redundância. Axe não encontrou violações na pilha testada. |
| OV28 | Com oito avisos, a fração visível do último botão após tentar rolar era zero em 320 × 480 e 740 × 320. Com seis, o centro da confirmação atingia um aviso em ambas. | A pilha rola dentro da altura disponível. Pelo menos 99% do último botão fica visível após rolar. A confirmação recebeu o clique nas duas telas pequenas e em 1280 × 780. Com máscara modal, a pilha fica atrás da máscara até o fechamento. Painéis sem máscara preservam a ordem anterior. |
| OV29 | Um observador com falha deixava a confirmação sem chamador. Na expiração, uma exceção interrompia os avisos aos outros assinantes. | A abertura falha remove apenas o diálogo correspondente, preserva o aninhado e propaga o erro. A expiração registra a exceção e continua notificando os demais. A confirmação pendente em um escopo descartado termina sem aceite. |
| OV30 | Faltavam medições comparáveis da fila e da retenção. | Duas tentativas concorrentes de dispensa por ocorrência, alternando pausas, resultaram em exatamente 1.000 fechamentos para 1.000 ocorrências da mesma mensagem. |

Na primeira matriz Chromium WebAssembly, reabrir pelo teclado após cancelar falhou. Em duas de seis tentativas instrumentadas, a barra de espaço gerou o clique após o retorno de foco, sem abrir o segundo diálogo. O exemplo passou a liberar a proteção contra nova abertura quando a confirmação aceita fechar. Houve 12 reaberturas em 12 tentativas depois da mudança. A regressão repete quatro ciclos sem espera artificial, confirma no fim e verifica a remoção.

## Medições do serviço em memória

As duas versões foram compiladas em Release, com .NET 10 e quatro processadores lógicos configurados para o runtime. Para reproduzir, use a mesma cópia de [measure-notifications.cs](../../scripts/measure-notifications.cs) nas duas árvores e execute `dotnet run --file scripts/measure-notifications.cs -c Release`. Alterne a ordem das versões a cada par de processos. Use `-- --retention` para o ensaio separado com referências fracas.

Cada amostra enfileira 1.000 ocorrências persistentes da mesma mensagem e chama Clear. Quatro pares de processos, cinco aquecimentos e dez amostras por cenário e processo, totalizando 40 medições por versão e cenário. As medianas usam Stopwatch e bytes alocados pela thread corrente. [Dados brutos em CSV](notifications-ov30-timings.csv).

| Leitura de Messages | Tempo OV24 | Tempo OV30 | Bytes OV24 | Bytes OV30 | Redução de alocação |
| --- | ---: | ---: | ---: | ---: | ---: |
| Sem leituras intermediárias | 4,6125 ms | 0,087 ms | 8.168.192 | 56.120 | 99,3% |
| A cada envio | 4,674 ms | 4,418 ms | 8.168.192 | 4.156.120 | 49,1% |

A maior redução corresponde a uma rajada sem observadores que leiam a fila. Ler a cada envio ainda exige uma cópia crescente. O ensaio exclui renderização, tráfego Blazor, temporizadores e latência percebida no navegador.

No ensaio de retenção, cada versão enfileirou 1.000 mensagens distintas com duração de 60 segundos. Após leitura, Clear e coleta forçada com o serviço ainda vivo, ambas ficaram com zero mensagens ativas e zero referências fracas vivas. Isso cobre o cenário de cancelamento medido, sem comprovar ausência de vazamentos em outros fluxos.

## Validação local

- 3.568 testes unitários aprovados e oito testes Python de overlays aprovados.
- Server com Chromium, Firefox e WebKit, 71 aprovações por motor. WebAssembly com Chromium e Firefox, 68 aprovações e três exclusões por motor por exigirem circuito Server. Total de 349 aprovações e seis exclusões na matriz final.
- Matriz focada em notificações, confirmações, diálogos, interação e ciclo de vida de overlays, concorrência, calendários, seletores e formulários com grid. A publicação local de WebAssembly foi preparada em `/Omni.Blazor/` sem otimizações nativas de wasm-tools.
- ApiCompat contra a DLL compilada de OV24 sem quebras. Verificações de segurança assíncrona, tokens, literais e formatação passaram. O formatador emitiu aviso de carregamento do workspace.
- Testes automatizados de teclado, foco, dimensões, clique e axe. Faltam validação com leitores de tela reais e interação em dispositivos físicos.
