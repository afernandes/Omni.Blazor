# DataGrid remoto com HTTP, teclado e linhas estruturais

## 1. Provedor HTTP e SQLite

O cenário em [http_grid.py](../../benchmarks/Omni.Blazor.ManagedLoad/http_grid.py)
cria um banco temporário de um milhão de registros, com chave inteira contínua
de 1 a 1.000.000. Um servidor HTTP escuta apenas em 127.0.0.1 na porta 53979.
O HttpClient do componente de ensaio busca dados reais no Server e no WebAssembly.
O banco usa uma busca por chave ordenada com limite. A equivalência entre a chave
e o deslocamento depende do conjunto sem lacunas. Não extrapolar para tabelas
com exclusões, filtros, contagem dinâmica ou outra ordenação.

No Chromium local, início, meio e fim geraram três requisições em cada host.
Os pares de Skip e Top foram (0, 32), (499993, 14) e (999990, 14).
O teste confere os valores vindos do SQLite, inclusive o registro 1.000.000.
O número de chamadas pode variar durante a medição inicial do navegador.

## 2. Concorrência e recuperação

O ensaio bloqueia a resposta em 25% da barra, salta para 75% e exige que o
novo registro apareça antes de liberar a solicitação antiga. Dois erros HTTP 503
exercitam a volta ao trecho já carregado e a tentativa manual.

Antes da correção, a volta mantinha um alerta obsoleto. No WebAssembly, a altura
da área de rolagem oscilava entre 358 e 302 px e o provedor recebia novas
solicitações ao aparecer a mensagem. A janela anterior agora conserva sua posição.
A volta ao trecho em memória limpa o erro e a alteração de altura causada pelo
alerta não dispara a consulta novamente. Há uma verificação de chamada única
durante oito quadros antes do clique em tentar novamente.

## 3. Retenção

A série de 100 ciclos antecedeu as mudanças de teclado. Cada ciclo usa a grade
em uma página persistente, visita o meio e o fim, desmonta
a grade e mede referências fracas após coleta explícita nas amostras. Valores em
bytes do heap gerenciado de todo o host local, em Release com Chromium.

| Host | Ciclo 1 | Ciclo 50 | Ciclo 100 | Grades vivas nas amostras |
| --- | ---: | ---: | ---: | ---: |
| Server | 11.220.632 | 14.215.504 | 13.210.744 | 0 |
| WebAssembly | 6.306.184 | 6.271.984 | 6.271.984 | 0 |

A série não mostrou retenção cumulativa das grades. A coleta forçada, os caches
do host e os tempos de execução influenciam os valores. O ensaio não mede a
memória nativa do navegador nem substitui uma sessão prolongada em produção.

## 4. Navegação por teclado

Com `AllowKeyboardNavigation`, `RemoteVirtualize` e chave estável, Home e End
buscam as extremidades. As setas atravessam as janelas. O índice ARIA corresponde
à posição global, e o foco usa um único ponto de tabulação entre as linhas
elegíveis. `SelectionFollowsFocus=false` deixa a seleção para Enter ou Espaço.

O teste de corrida mantém End pendente e exige que Home cancele essa consulta
mesmo quando a linha inicial ainda está no DOM. O teste em navegador percorre
End, seta acima, Home e 39 avanços, verificando foco, seleção e posição em
relação ao cabeçalho fixo. A entrada em uma nova janela usa uma linha interior
para evitar que uma linha parcialmente visível receba foco sob o cabeçalho. Na matriz final, Chromium, Firefox e WebKit passaram em Server e WebAssembly,
com dois novos ciclos de liberação por combinação e zero grades vivas nas amostras.
A busca de uma linha elegível examina a janela e no
máximo uma janela adicional por tecla. Se houver trechos inteiros desabilitados,
o usuário poderá precisar rolar. Não houve homologação manual com leitor de tela.

## 5. Altura variável

O [ensaio de altura](../../benchmarks/Omni.Blazor.ManagedLoad/height_probe.py)
usa 100.000 registros e compara o índice da primeira linha visível em 50% da
barra com a posição calculada pela soma das alturas. Os índices começam em zero.
Chromium, Firefox e WebKit reproduziram os mesmos resultados nos dois hosts.

| Distribuição | Esperado | Observado | Desvio em registros |
| --- | ---: | ---: | ---: |
| 55 px em todas as linhas | 49.997 | 49.997 | 0 |
| 165 px nas 25.000 primeiras e 55 px nas demais | 24.999 | 49.997 | 24.998 |

A mediana da janela visível não informa a altura de trechos distantes. Manter
a altura uniforme como requisito do modo atual. Para uma opção futura, avaliar
um índice de alturas acumuladas por bloco, com estimativas para blocos ainda
desconhecidos, medição das linhas montadas e preservação da chave e deslocamento
da linha superior ao corrigir estimativas. Invalidar medidas após mudanças de
largura, densidade ou conteúdo. Posições exatas antes da primeira visita a um
bloco exigiriam medidas fornecidas pelo provedor ou alturas calculáveis.

## 6. Agrupamento e hierarquia

Em `DataGridModels.cs`, GridState fornece Skip, Top e GroupBy. GridLoadResult
fornece registros, total filtrado, grupos e agregados opcionais. O contrato atual
não especifica o total de linhas visuais expandidas nem os caminhos abertos.

Em `OmniDataGrid.razor`, BuildGroups e RebuildFlatGroupRows materializam cabeçalhos,
dados e rodapés. Um grupo com dez registros, cabeçalho e rodapé ocupa doze
posições quando aberto e uma quando fechado. Montar o grupo separadamente em
duas janelas pode duplicar o cabeçalho e calcular agregados parciais.

Em `OmniDataGrid.razor.cs`, PrepareHierarchyAsync aplica a expansão à coleção
recebida e usa limites de profundidade, memória e concorrência. Com duas raízes
e três filhos abertos sob a primeira, a segunda raiz passa do índice 1 ao 4.
O deslocamento de registros deixa de identificar uma linha visual.

Recomenda-se um provedor separado para linhas visuais, começando por agrupamento
de um nível. A consulta precisa versionar ordenação, filtro e caminhos expandidos.
A resposta precisa informar total visual, tipo da linha, chave estável, caminho,
nível, expansão e agregados completos. Na hierarquia, preservar os limites atuais
e devolver o foco ao ancestral ao recolher. Testar grupos divididos, expansão
durante consultas pendentes e alterações no total antes de liberar a combinação.
As regressões atuais exigem rejeição antes da consulta em agrupamento, filhos
locais ou assíncronos, detalhes e intervalos de células.

## Reprodução local

Compilar cada host com `-c Release -p:OmniManagedLoad=true` e executar em
Development. Com os navegadores do Playwright instalados e um host de cada vez,
executar a partir da raiz do repositório.

```powershell
python benchmarks/Omni.Blazor.ManagedLoad/http_grid.py http://127.0.0.1:53975 100 chromium
python benchmarks/Omni.Blazor.ManagedLoad/height_probe.py http://127.0.0.1:53975
```

O argumento de ciclos pode ser zero para testar somente HTTP e teclado.
A página de ensaio fica fora da compilação normal.
