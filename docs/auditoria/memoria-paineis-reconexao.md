# Memória, painéis flutuantes e reconexão

## 1. Snapshots completos do CRUD

O ensaio local em Chromium Release usou dois contextos independentes por host na demo de DataGridForm. Ambos executaram cinco ciclos de aquecimento com criação, edição e exclusão. Depois disso, apenas a página 0 continuou com operações. A página 1 ficou ociosa. O teste usa coleta explícita, mede o heap JS usado em bytes e percorre o grafo completo do V8 por largura, ignorando arestas fracas. Os snapshots brutos ficam em memória.

| Host e página | Após aquecimento | Mais 25 ciclos | Mais 50 ciclos acumulados |
|---|---:|---:|---:|
| Server CRUD | 3.922.200 | 4.551.860 | 4.370.396 |
| Server ocioso | 3.926.424 | 3.923.108 | 3.923.108 |
| WASM CRUD | 4.865.856 | 5.195.040 | 5.306.232 |
| WASM ocioso | 4.873.956 | 4.869.868 | 4.869.868 |

Nas duas janelas, o maior aumento de tamanho próprio agregado foi em nós de código. No Server, os aumentos foram 322.896 e 59.664 bytes. No WASM, 294.232 e 94.044 bytes. Os caminhos amostrados incluem funções de consulta do Playwright ligadas a InjectedScript, o cache de seletores do documento e registros de desempenho do Chromium.

Um caminho curto mostra alcançabilidade e não atribui o total do grupo àquela origem. O controle ocioso não separa todas as alocações do driver das alocações de aplicação. Há crescimento residual, principalmente no WASM. Não há evidência suficiente para atribuí-lo a um componente ou descartar vazamentos. Próximo controle útil seria executar as mesmas transições sem consultas repetidas de acessibilidade do driver. O ensaio não mede o heap gerenciado.

## 2. Custo dos observadores

Um formulário sintético cria pares de botões e entradas com papel de combobox. A medição usa os registros reais de Select e AutoComplete e exclui a criação do DOM e a renderização Blazor. A linha de base já contém os controles. Medianas de sete execuções após um aquecimento por tamanho no Chromium Server.

| Campos | Montar em ms | Descartar em ms | Delta JS montado em bytes | Delta após descarte em bytes |
|---:|---:|---:|---:|---:|
| 50 | 0,2 | 0,1 | 9.252 | 104 |
| 100 | 0,3 | 0,1 | 18.508 | 12 |
| 500 | 0,9 | 0,3 | 92.928 | 12 |

A ordem de grandeza observada não justificou compartilhar registros entre componentes. Os deltas não incluem toda a memória nativa do navegador.

Para reproduzir os dois ensaios, iniciar a demo do host desejado em Release e usar a origem local correspondente. Os scripts exigem Playwright Python e Chromium.

```powershell
python scripts/audit_crud_heap.py http://127.0.0.1:48175
python scripts/measure_option_observers.py http://127.0.0.1:48175
```

## 3. Sobreposição e teclado

O teste com o controle real dentro de uma camada registrada pelo módulo de overlay reproduziu o fechamento indevido do diálogo ao pressionar Escape em Select e AutoComplete. O evento agora chega ao controle que mantém a lista expandida. O segundo Escape continua disponível ao diálogo. A suíte também cobre empilhamento, retorno de foco, composição e descarte.

## 4. Calendários

A abertura agora registra clique externo, saída por Tab e posicionamento no mesmo pedido. Um observador temporário acompanha os filhos diretos da âncora enquanto o calendário está aberto. Uma geração identifica cada abertura para que uma conclusão antiga não retire o painel novo. Não há registro durante o repouso. O foco inicial continua distinto para data, apenas hora e intervalo.

| Mediana até o primeiro quadro com calendário aberto | Antes | Depois |
|---|---:|---:|
| DatePicker | 134,85 ms | 79,75 ms |
| DateRangePicker | 147,15 ms | 80,15 ms |

Chromium Server, atraso artificial de 60 ms apenas nos envios para o WebSocket Blazor, dois aquecimentos e seis amostras por versão. O intervalo medido vai de pointerdown até o primeiro callback de animação com grade dentro de um popover aberto. Escape fecha cada ciclo. Os valores não representam pintura física nem latência de produção.

## 5. Reconexão

Além dos cenários de confirmação, salvamento, edição e perda de circuito, o teste de validação interrompe o WebSocket quando o botão entra em verificação assíncrona. Com nome ocupado, exige a preservação do texto e da mensagem sem confirmação. Depois aceita a correção e exige exatamente uma confirmação. O provedor é o da demo local. Recuperação persistente de rascunho continua opcional.

## 6. Indicadores no CI

O artefato interaction.json inclui p50 e p95 de AutoComplete, MultiSelect e EntityPicker. O resumo do CI também mostra o p95 dos três controles. O verificador rejeita casos ausentes, duplicados, com falha, com número de amostras incorreto ou percentis inconsistentes. A latência desses três painéis permanece informativa enquanto o histórico cresce. Os [limites do Select](latencia-e-ciclos.md) continuam em vigor.

## Validação

Passaram 3.102 testes .NET e 44 testes Python. A matriz de painéis incluiu 50 testes em cada combinação de Server e WASM com Chromium, Firefox e WebKit. Os 300 casos passaram. O teste de validação durante a reconexão do Server passou com os dois valores de entrada nos três motores. A alteração final de descarte de controles nunca abertos foi coberta pela suíte .NET após a compilação dos hosts da matriz.

O verificador processou os dois TRX locais de Chromium e o TRX de Server do PR 167. No artefato desse PR, a abertura por ponteiro apresentou p95 de 47,6 ms no AutoComplete, 31,9 ms no MultiSelect e 31,7 ms no EntityPicker. São dez observações por controle, insuficientes para estabelecer limites bloqueantes.
