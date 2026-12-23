# DataGrid — lotes 159 a 168

Base 017b5d9, .NET 10.0.405 em Windows, Release. O Playground permaneceu pausado. Não houve mudança na API pública. As medições são locais e incluem o custo do ambiente de teste.

## 159, 161 e 162 — custo de atualizar a grade

No cenário do lote 158, 50 mil linhas locais ou provedor síncrono com total simulado de um milhão de linhas, 25 linhas visíveis, oito somas. Dez aquecimentos e 50 atualizações por cenário, mediana das alocações de todo o processo bUnit. Compilação em camadas desativada para esta série.

| Cenário | Mediana em bytes | Mediana em ms | p95 em ms |
|---|---:|---:|---:|
| Remoto antes | 661.448 | 0,80 | 1,35 |
| Remoto após construir a consulta somente uma vez | 661.192 | 1,17 | 1,88 |
| Remoto após evitar o desenho intermediário | 326.848 | 0,48 | 1,25 |
| Local antes | 9.925.840 | 16,25 | 24,93 |
| Local depois com Property | 9.925.840 | 18,84 | 24,56 |
| Local depois com AggregateProperty | 325.344 | 10,93 | 13,44 |

A economia remota de 50,6% veio principalmente da renderização. Uma carga que já terminou não precisa exibir a página antiga com indicador de espera. O teste observa os dados passados ao seletor de célula. Quando a consulta demora, a grade ainda indica ocupação e descarta respostas obsoletas.

A redução local de 96,7% exige o seletor decimal já disponível em AggregateProperty. Property devolve object e encaixota os inteiros. O cenário padrão com array não melhorou em alocações. A medição temporal oscilou sob carga concorrente e não estabelece ganho geral. A paginação de List<T> usa GetRange para copiar a janela sem iteradores extras. Esse caminho é coberto por redução e esvaziamento da lista, sem atribuir a ele o ganho observado com o seletor.

## 160 — montagem em navegador

[Resultados completos](evidencias/datagrid-160.json). Chrome local em modo headless, Blazor Server em loopback, Radzen.Blazor 13.8.1, área de 1.366 × 850, grade com 50 linhas e 20 colunas. Cinco aquecimentos e 100 montagens por configuração. O intervalo termina dois quadros após aparecerem as 50 linhas com células na primeira linha.

| Configuração | Omni mediana / p95 (ms) | Radzen mediana / p95 (ms) |
|---|---:|---:|
| Todas as colunas | 48,90 / 67,20 | 76,10 / 112,00 |
| Virtualização horizontal | 45,65 / 51,20 | 73,80 / 87,90 |

A primeira configuração montou 20 células por linha nas duas grades. Na segunda, Omni montou 15 e Radzen 14 ou 20 no instante de leitura. Os controles usam seus estilos e margens de virtualização próprios. Resultados de montagem não permitem concluir sobre edição, consulta remota, outros navegadores ou WebAssembly.

## 163 — virtualização nos dois eixos

Em 10.000 linhas por 100 colunas, altura de 440 px, foram verificadas 50 posições alternadas nos extremos. A célula de cada canto precisava ter o conteúdo esperado e apontar para o cabeçalho correto. Pico observado de 273 células de dados com índice de coluna. O teste falha ao atingir 5.000 ou se houver erro JavaScript.

## 164 a 166 — integração, concorrência e recuperação

- EF Core 10.0.16 sobre SQLite em memória. Filtro de ímpares, ordem decrescente, projeção sem rastreamento, contagem e leitura da segunda página sobre 101 registros.
- Dois contextos com conexões distintas no mesmo banco. Uma gravação concorrente na segunda linha provoca conflito de versão. A transação inteira é revertida, a primeira linha permanece intacta e a edição local pode ser resolvida.
- Uma exceção de transporte simulada após SaveChangesAsync deixa o resultado incerto. A segunda tentativa não repete a gravação. O teste consulta as duas linhas por outra conexão e confirma o identificador antes de reconciliar.
- Leitura pendente substituída, com cancelamento e exceção tardia simulada. A página mais recente permanece visível e sem erro obsoleto.

O banco é real e efêmero. A troca de usuários foi reproduzida com versões desatualizadas em uma ordem controlada. Não houve falha física de rede, teste de bloqueio simultâneo ou validação em outro SGBD.

## 167 — retenção após desmontagem

[Coletas](evidencias/datagrid-167.json). Foram 505 ciclos por modo, 1.010 no total. A contagem após coleta ficou em 64 nós sem janela e 66 com janela. Uma referência fraca continuou viva em cada amostra. Heap JS de 3,25 para 3,62 MB e de 3,06 para 3,72 MB, respectivamente. A memória gerenciada é do processo inteiro. A estabilidade do DOM não descarta retenção. Investigar as raízes da última instância e comparar snapshots do heap após estabilização é o próximo passo recomendado.

## 168 — regressão e reprodução

3.343 testes .NET, 78 testes Python e verificação de assincronismo aprovados. O CI Ubuntu passa a verificar medianas de até 500.000 bytes para a atualização remota e a soma tipada local, e 11.000.000 para o seletor local genérico. Os limites incluem margem para variação e precisam de confirmação no runner Linux. Os tempos são informativos. O programa também verifica as 25 linhas e os oito valores de soma. O ensaio de navegador permanece separado do CI.

Execute na raiz com Python Playwright e Chrome instalado, em PowerShell, em uma sessão dedicada.

~~~powershell
dotnet run -c Release --project benchmarks/GridRefresh -- --check
dotnet run -c Release --no-build --project benchmarks/GridRefresh -- --typed --check
dotnet build -c Release benchmarks/GridBrowser
$env:GRID_BROWSER_CHANNEL = "chrome"
python benchmarks/GridBrowser/measure.py
$env:GRID_STRESS = "1"
python benchmarks/GridBrowser/measure.py
Remove-Item Env:GRID_STRESS
$env:GRID_OMNI_ONLY = "1"
$env:GRID_CYCLES = "505"
python benchmarks/GridBrowser/measure.py
dotnet test test/Omni.Blazor.Tests -c Release
~~~
