# OmniSpreadsheet — lotes 69 a 78

Continuação dos [lotes 59 a 68](planilha-59-68.md). O exemplo em `/showcase/spreadsheet` usa o componente real. O [guia do pacote](../../src/Omni.Blazor.Spreadsheet/README.md) contém os contratos e exemplos de uso.

## Armazenamento e cálculo

| Lote | Alteração | Regressão |
|---|---|---|
| 69 | Cada aba mantém até 100.000 células preenchidas e 8.388.608 unidades UTF-16 de conteúdo bruto. Limpar libera uma posição. O DataGrid mantém seus próprios limites. | Preencher 100.000 posições em lotes, rejeitar excedente, trocar um endereço por outro, desfazer e refazer. |
| 70 | A fórmula registra as fontes lidas. A edição percorre apenas as dependências atingidas e remove ligações obsoletas. | Alternar ramos de IF, modificar uma dependência, conferir o recálculo transitivo e evitar ciclos falsos. |
| 71 | Referências entre abas, inclusive intervalos e nomes com apóstrofos. A cadeia completa compartilha limites de avaliação. | Resolver aba criada depois da fórmula, propagar desfazer, detectar ciclo cruzado e recuperar após correção. |
| 72 | Transferência interna entre abas da mesma pasta. A colagem de recorte valida origem e destino antes da mudança. | Destino bloqueado, cópia com referências mistas, reversão coordenada, troca de aba no navegador. |

Cada alteração continua limitada a 10.000 células. As fórmulas aceitam até 10.000 células por intervalo, 30.000 passos por avaliação e profundidade de dependência limitada. O grafo permite até 250.000 ligações por aba de origem das fórmulas. A capacidade de endereçar um milhão de linhas não implica armazenar ou renderizar um milhão de células preenchidas.

### Medição de recálculo

O [ensaio reproduzível](evidencias/planilha-78.cs) usa um projeto console net10.0 em Release com referência à DLL da planilha. São 4.000 valores e 4.000 fórmulas independentes. Após aquecer o cache e executar dez iterações de preparação, cada amostra altera A1 e verifica B1. Foram 100 amostras em cada versão. O custo inclui a gravação e o histórico, sem navegador.

| Código | Mediana (ms) | P95 (ms) | Bytes alocados na thread por operação |
|---|---:|---:|---:|
| Antes dos lotes, base 4752f40 | 0,9435 | 1,3031 | 227.512 |
| Após armazenamento e grafo, lote 71 | 0,0205 | 0,0327 | 3.552 |
| Repetição final, lote 78 | 0,0051 | 0,0101 | 3.560 |

A diferença inclui a troca do armazenamento e a remoção das varreduras integrais. O ensaio considera uma única fórmula dependente da célula alterada. Uma árvore com grande número de dependentes exige mais trabalho.

## Interoperabilidade e interação

| Lote | Alteração | Limites e validações |
|---|---|---|
| 73 | `preserveFormulas: true` na escrita e na leitura de XLSX. | Por padrão são usados valores. O analisador verifica também ramos inativos. Funções desconhecidas, vínculos externos e fórmulas compartilhadas ou matriciais usam o resultado em cache. |
| 74 | N0, P0, F2 e D, além dos formatos do ciclo anterior. | Suporte a datas ISO e seriais inteiros com formato interno 14. As épocas 1900 e 1904 são distintas. O serial 60 de 1900 permanece numérico. Não há reconstrução de estilos arbitrários do Excel. |
| 75 | Até dez operações de histórico por aba, inclusive formatação, mesclagem horizontal e dimensões. | Ajuste de largura e altura em um único passo. Recorte entre abas só pode ser revertido quando está no topo dos dois históricos. Alterar proteções invalida histórico incompatível. |
| 76 | `Worksheet.ViewRows` e `AllowRangeView` para ordenar e filtrar sem mover o conteúdo. | Projeção estável de até 100.000 linhas. O filtro consulta o texto exibido. A edição usa o índice original. Reaplique para reordenar. Uma busca vazia informa a ausência de resultados e mantém a visualização anterior. |
| 77 | Home, End, Ctrl ou Command com Home e End, Page Up, Page Down, seleção com Shift e navegação do editor. | Verificação nos extremos virtualizados de A1 a CV1000. O limite de 10.000 células continua valendo para a seleção. |
| 78 | Validação integrada. | Testes de componente, navegador, compatibilidade e leitura independente do XLSX. |

O ensaio com openpyxl importou um arquivo gerado externamente com a data 2024-02-29 e a fórmula YEAR(A1). Na volta, o leitor reconheceu a data, a fórmula entre abas `=Sheet!B1+1` e o valor em cache 2025. A expressão com WEBSERVICE em ramo inativo foi gravada apenas como valor. Não foi executado o Excel de desktop.

## Resultado local

- 3.249 testes .NET passaram, nenhum ignorado. As descobertas de testes Python em `scripts` e `scripts/tests` passaram com 49 e 29 casos, respectivamente.
- Dez cenários por combinação de Chromium, Firefox e WebKit com Server e WebAssembly. Os 60 passaram. Além dos sete cenários do ciclo anterior, foram exercitados troca de aba com colagem e desfazer, edição na projeção filtrada e seleção por teclado nos extremos virtualizados. A matriz inclui axe e toque emulado. Leitor de tela e dispositivo físico não foram testados.
- Server e WebAssembly compilados em Release sem erros ou avisos. ApiCompat sem incompatibilidades para a DLL da planilha contra 0.13.0. Catálogo regenerado, verificações de localização, tokens, segurança assíncrona e formatação aprovadas. O formatador emitiu aviso ao carregar a solução.
