# Datas e períodos • DT01 a DT06

Base local `2e4f7ae` (IN07 a IN12). O trabalho foi feito na biblioteca, nos testes e na página de referência `/showcase/datepicker`. Playground e recuperação de rascunhos ficaram fora do escopo.

## Contrato de entrada

- **DT01.** O formato informado ou inferido pela cultura é exato. Espaços externos são removidos. Sob en-US, com `dd/MM/yyyy`, a entrada `12/31/2026` era reinterpretada na ordem americana e `03/04` ganhava o ano corrente. Agora ambas são rejeitadas. O valor anterior é restaurado ao sair do campo. `ParseInput` continua tendo precedência, inclusive quando devolve null. Consumidores que aceitavam múltiplos formatos devem declará-los no parser customizado.
- **DT02.** `DateOnly` representa uma data civil. `DateTime` sem deslocamento explícito mantém o Kind existente. `DateTimeOffset` usa por padrão a data curta, hora e deslocamento. O parâmetro opcional `TimeZone` atua em `DateTimeOffset`. A conversão de um instante com deslocamento explícito ocorre antes da verificação de MinDate e MaxDate, na data exibida. Para horários civis sem deslocamento, o fuso informado rejeita lacunas e horas repetidas. Use o formato com `zzz` para distinguir as duas ocorrências. Sem fuso, o editor preserva o deslocamento existente ou adota UTC para um novo valor. Um deslocamento fixo, sozinho, não contém regras futuras de horário de verão.
- **DT03.** O foco permanece no campo durante a digitação. Seta para baixo entra no calendário. Enter ou Escape fecha o painel e restaura o texto correspondente ao último valor válido. Valores válidos continuam sendo publicados durante a edição. Escape não desfaz uma publicação anterior. Entradas intermediárias de composição não são publicadas. O exemplo de terminal aceita oito dígitos usando `ddMMyyyy` e o teclado virtual Omni. É um formato fixo, sem máscara que insira barras.
- **DT04.** A seleção manual em ordem inversa é ordenada. Atalhos com limites bloqueados continuam recusados. Fins de semana no interior do intervalo continuam permitidos quando apenas os extremos são validados. O componente impede publicações concorrentes enquanto os callbacks são executados. Uma conclusão tardia não fecha um painel reaberto. Os dois callbacks do consumidor permanecem separados e não constituem uma transação.
- **DT05.** Ao trocar de mês ou ano, a navegação mantém o dia quando possível e limita ao último dia disponível. O caso 31/01/2024 → fevereiro → Enter selecionava janeiro. O teste agora exige 29/02/2024. Ao trocar o ano para 2025, exige 28/02/2025. A grade não trata Enter de composição como seleção.
- **DT06.** A matriz identificou um pedido de foco enquanto a grade ainda tinha visibilidade CSS oculta. Painéis com foco automático agora são exibidos antes da primeira medição. A posição é definida no mesmo ciclo, antes da pintura. A regressão cobre digitação, composição, Escape e reabertura pela seta para baixo. Os testes de tooltip verificam a camada acima dos dois calendários.

## Medições

Em bUnit, seis novas regressões de leitura e atualização de formato falharam na base. Três regressões adicionais de foco, seleção e recomputação falharam antes do DT05. Na montagem com ViewMonth em janeiro de 2027 e RangeStart em dezembro de 2026, o contador interno do calendário passou de **5 para 1**. Trata-se de recomputações de estado, não de renderizações ou de tempo total.

No Windows, em .NET 10 Release, um delegado para `OmniDatePicker<DateOnly?>.TryParseUserInput` exercitou o formato `dd/MM/yyyy` em en-US. Cada amostra compreendeu 10 mil chamadas. Três lotes de aquecimento, mediana de onze lotes por execução e duas execuções por versão, na ordem base, atual, atual, base. Alocações da thread por chamada. Intervalos locais com outros processos ativos.

| Entrada | Base em ms | Atual em ms | Bytes por chamada, base → atual |
| --- | ---: | ---: | ---: |
| 29/02/2024 | 7,109–9,633 | 7,891–8,475 | 88 → 88 |
| 12/31/2026 | 15,852–26,553 | 5,089–5,242 | 88 → 64 |
| 03/04 | 16,739–17,602 | 4,333–4,672 | 88 → 64 |
| 31/02/2026 | 7,915–10,067 | 5,205–5,904 | 64 → 64 |

A data válida não apresentou ganho consistente. A remoção da segunda interpretação reduz o trabalho em entradas rejeitadas. A medição é do parser, sem DOM ou circuito Server.

Em uma página isolada no Chrome 159, 500 registros do novo editor foram montados, receberam composição pendente e foram descartados. Nenhum dos 500 elementos permaneceu acessível via WeakRef após dois frames e coleta explícita pelo protocolo do Chromium. A base não tinha esse registro. A medição não representa retenção de memória de uma sessão prolongada.

## Validação

Os 3.424 testes de unidade e componentes passaram em Release. Compilações finais dos dois hosts e dos testes de navegador sem erros ou avisos. A verificação de espaços e finais de linha dos arquivos C# alterados passou com aviso de carregamento do workspace. Os controles de segurança assíncrona, literais de localização e tokens passaram. A API foi regenerada pelo ManifestGen.

A primeira rodada reproduziu a perda de foco após Escape seguido por ArrowDown nos cinco ambientes. O rastreamento mostrou a chamada de foco com a grade ainda oculta. A compilação intermediária dos testes de diagnóstico encontrou o executável de testes em uso. O diagnóstico usou uma saída separada e as compilações Release foram repetidas com o executável liberado.

A suíte Server cobre os cenários de CalendarInteractionBrowserTests, Escape do DatePicker, a montagem e responsividade dos painéis móveis e a preservação do cursor nos controles de entrada. WebAssembly cobre CalendarInteractionBrowserTests, Escape do DatePicker e a montagem dos painéis. Os cenários se repetem entre motores. A entrada em bloco foi exercitada por preenchimento do navegador, sem integração com a área de transferência do sistema. O toque foi emulado pelo Playwright. Não houve ensaio com leitor de tela ou dispositivo físico.

| Ambiente Release | Cenários aprovados na última execução |
| --- | ---: |
| Server Chromium | 23/23 |
| Server Firefox | 23/23 |
| Server WebKit | 23/23 |
| WebAssembly Chromium | 13/13 |
| WebAssembly Firefox | 13/13 |
