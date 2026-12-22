# TreeGrid • lotes 109–118

## 109 • Comparação da janela virtual

O [programa de medição](evidencias/treegrid-109.cs) usa bUnit em Release, 500 raízes com nove filhos cada, uma coluna, 20 aquecimentos e 100 trocas da coleção de raízes por execução. Cada troca preserva 5.000 registros lógicos. Com `--virtual` o DOM teve 16 linhas. As versões foram executadas alternando a ordem a cada par. O contador de alocações cobre o processo, inclusive o executor bUnit. A medição não inclui pintura no navegador.

A primeira série comparou os lotes 98 e 108. As medianas em ms foram 3,22 / 4,41, 2,75 / 5,10, 5,38 / 7,27 e 3,56 / 5,35. Há diferença de tempo mesmo com alocações próximas de 690 kB em ambos. O código de reconstrução compartilhado mantinha dois conjuntos de chaves, embora cada chave só possa ocorrer uma vez em toda a travessia. O lote 109 mantém o conjunto global, que também detecta ciclos, e dimensiona a capacidade inicial pelo número de raízes e pela janela anterior, com limite de 8.192 para a estimativa histórica. O teste inclui simultaneamente um ciclo e dois irmãos com a mesma chave.

| Par | 108 mediana / p95 em ms | 109 mediana / p95 em ms |
| --- | ---: | ---: |
| 1 | 2,96 / 6,57 | 2,17 / 5,39 |
| 2 | 2,57 / 7,23 | 2,12 / 5,24 |
| 3 | 2,66 / 7,59 | 2,54 / 5,26 |
| 4 | 2,86 / 7,07 | 2,35 / 3,60 |

A mediana das quatro medianas passou de 2,76 para 2,26 ms. As alocações medianas caíram de 690.328 para 484.432 bytes por renderização em todos os pares. O ganho local é consistente nessa série. A variação entre séries impede atribuir toda a diferença histórica a um único fator.

## 110 • Inicialização no WebKit

No lote 108 os quatro timeouts ocorreram antes da presença do título e do evento de foco. O host WebAssembly agora identifica o conteúdo inicial com `data-omni-boot`. A fixture aguarda sua substituição por até 30 segundos e em seguida exige o evento real de foco no H1 com o limite original de 15 segundos. Os erros identificam a fase. Há testes de inicialização adiada, abertura a frio e recarga. A causa ambiental da lentidão anterior segue indeterminada.

## 111–112 • Seleção e concorrência

- A seleção em cascata indica estado parcial com `aria-checked="mixed"`. Selecionar todos os filhos da primeira página não seleciona automaticamente o pai quando existem páginas pendentes. A seleção explícita do pai inclui filhos recebidos posteriormente. Não se baixam páginas adicionais para calcular a seleção.
- A recarga invalida a busca e a edição ainda em validação. O resultado antigo não pode sobrescrever uma nova edição. Mudanças estruturais pendentes bloqueiam novas mudanças, edição e pesquisa. Persistência já iniciada e validação dos dados remotos continuam sob responsabilidade do consumidor.

## 113 • Exportação progressiva

`ReadRemoteRowsAsync` produz cabeçalho e linhas mediante demanda. `ExportRemoteCsvAsync` escreve UTF-8, usa a proteção de planilhas do DataGrid e conserva o fluxo aberto. Para N nós, mantém as chaves já vistas para impedir duplicatas, a página em uso e o buffer de escrita. Não tem memória constante. O teto padrão continua em 100.000 células. Descarte a saída parcial em caso de falha ou cancelamento. XLSX e PDF ainda materializam a tabela validada. Os testes cobrem parada antecipada, aspas, separadores e texto semelhante a fórmula.

## 114–117 • Interação e preferências

- Com `AllowColumnSettings`, arrastar a borda ajusta a largura entre 96 e 1.200 px. A alça junto ao título permite mover a coluna. Os botões do menu continuam disponíveis para teclado. Escape cancela o gesto.
- `AllowRowDrop` e `ChangeRequested` habilitam a transferência de um nó para um novo pai visível. `CanReparent` aplica uma regra da aplicação. A árvore rejeita ciclos, versões desatualizadas e destinos inválidos. O exemplo de equipes mantém a alternativa Transferir para teclado. Só a aplicação pode verificar permissões e ancestrais ausentes do cliente.
- Layouts novos recebem versão 1. A versão 0 preserva os dados legados. Versões futuras são recusadas antes de aplicar alterações. O armazenamento automático permanece opcional e limitado às preferências de coluna.

## 118 • Validação integrada

- Em Release, 3.291 testes .NET aprovados, sem falhas nem ignorados. As duas suítes Python passaram com 49 e 29 testes.
- Server e WebAssembly compilaram sem erros ou avisos. O APICompat não encontrou quebras no Omni.Blazor, Spreadsheet e Reporting com as referências locais. Manifesto e 544 chaves de localização regenerados. Passaram a verificação sintática do módulo JS e os controles de tokens, literais de localização e segurança assíncrona.
- A matriz foi executada duas vezes. A segunda rodada inclui a revisão da árvore controlada externamente e a proteção para folhas declaradas. Cada rodada teve dez aprovações em cada combinação de navegador e host. São 60 cenários por rodada, oito de TreeGrid e dois de navegação por combinação.
- O teste de gestos usa toque emulado pelo protocolo do Chromium para ajustar a largura e mouse nos outros motores. Também cobre toque na seleção, Escape, reordenação e transferência entre departamentos. A transferência por botão continua coberta pelo teste de teclado. Há varredura automatizada de acessibilidade da página.
- Tempos até o foco real no H1 do teste de navegação em `/showcase/select`, medidos na rodada final, em ms.

| Host | Chromium abertura / recarga | WebKit abertura / recarga | Firefox abertura / recarga |
| --- | ---: | ---: | ---: |
| Server | 817 / 133 | 1.004 / 377 | 1.153 / 270 |
| WebAssembly | 1.579 / 1.011 | 2.468 / 1.295 | 2.992 / 2.183 |

Os dados do exemplo e os provedores de teste são controlados. A validação não inclui dispositivos físicos, leitores de tela, uma API de produção ou aplicativos de escritório. As duas execuções bem-sucedidas não descartam recorrência de lentidão no WebKit.

### Medição final dos lotes integrados

O mesmo programa executou quatro pares alternados dos binários 108 e 118 depois da validação de formatação. A verificação dos arquivos C# alterados terminou com código 0 e um aviso ao carregar o workspace.

| Par | 108 mediana / p95 em ms | 118 mediana / p95 em ms |
| --- | ---: | ---: |
| 1 | 1,33 / 4,23 | 1,03 / 3,00 |
| 2 | 1,14 / 3,19 | 1,08 / 1,21 |
| 3 | 1,52 / 5,08 | 1,24 / 3,40 |
| 4 | 1,39 / 3,85 | 1,18 / 1,53 |

A mediana das medianas caiu de 1,36 para 1,13 ms (16,9%). A alocação mediana por renderização passou de 690.328 para 484.472 bytes (29,8% a menos), com 16 linhas renderizadas em ambos os casos. A comparação vale para a janela padrão sem edição ou seleção múltipla ativa. As diferenças na referência entre séries reforçam a importância de comparar pares próximos.
