# Circuitos, janelas remotas e descarte

Auditoria de 19/12/2026 sobre a base `d4313ea`. O Playground continua pausado.
A recuperação de rascunhos exige configuração explícita pelo consumidor.

## 1. Memória após navegações

No Chromium, com coleta explícita e um circuito, a sonda observou 2.500 referências
.NET e 1.000 nós DOM em grupos de 20. Nenhuma dessas referências permaneceu viva
nas respectivas verificações. Em cada marco abaixo havia 45 nós DOM, 34 listeners
e dois documentos. As contagens globais foram 3 em window e 14 em document.

| Ciclos | Heap JS usado (bytes) | Nós do snapshot | Soma dos tamanhos próprios (bytes) |
| ---: | ---: | ---: | ---: |
| 100 | 3.449.156 | 82.745 | 4.971.961 |
| 300 | 3.566.788 | 86.323 | 5.254.811 |
| 500 | 3.615.492 | 88.959 | 5.442.723 |

O snapshot inclui objetos nativos. A soma dos tamanhos próprios e o heap JS
medem conjuntos diferentes. Nos dois intervalos de 200 ciclos surgiram mais
600 conjuntos de consultas de mídia por intervalo. Um caminho forte amostrado
passa por HTMLDocument → StyleEngine → HeapHashTableBacking → MediaQuerySet →
HeapVectorBacking → MediaQuery → MediaQueryFeatureExpNode. Esses quatro últimos
grupos cresceram respectivamente 14.400, 14.400, 19.200 e 48.000 bytes por
intervalo. O crescimento de código caiu de 101.556 para 41.892 bytes.
Uma execução de controle instrumentou matchMedia durante 100 ciclos e registrou
uma chamada para a preferência de tema escuro. Em HTML simples, 100 inserções
e remoções por tipo de controle (input, button, select, textarea e dialog) deixaram
a contagem de MediaQuerySet em zero sem CSS e em 20 com omni.css. A primeira série
com SVG adicionou um conjunto em ambos os casos. O controle não reproduziu o
crescimento linear. Falta isolar a contribuição de cada transição do circuito.
A amostra não comprova vazamento da biblioteca.

Use uma pasta nova para cada captura. Guarde os snapshots localmente, pois podem
conter dados da sessão.

```powershell
$folder = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --heap-snapshots $folder
python scripts/compare_navigation_heap.py $folder
```

## 2. DataGrid remoto

O registro de cada coluna repetia a consulta inicial. Com 100 colunas, virtualização
nos dois eixos, total lógico de um milhão de linhas e duas atualizações explícitas,
o provedor recebeu 103 chamadas antes e 3 depois. A janela é limitada a 128 itens.
A massa é sintética e o teste não aloca um milhão de linhas. A carga remota
fica a cargo do ciclo de parâmetros e das atualizações. O registro de coluna
invalida o layout congelado para o próximo desenho. O caminho local permanece igual.

`GridRemoteWindowTests` verifica paginação, cancelamento, sucesso tardio e erro
tardio com o provedor ignorando cancelamento. A janela mais nova deve sobreviver.

## 3. Expiração definitiva

O cenário HTTP grava a versão e o recibo em SQLite, interrompe a resposta,
desliga a rede e fecha o WebSocket. Aguarda o encerramento do circuito e a captura
do mesmo identificador antes de recarregar e reabrir a linha. Nos três motores
houve dois circuitos abertos, um encerrado, um POST, uma consulta de recibo e
versão final 2. A operação foi conciliada pelo teclado.

O teste usa um único usuário sintético e armazenamento em memória sobre o
processo sobrevivente. Em produção, isole o estado por usuário, entidade e sessão.
Reinício do processo e troca de servidor ficam fora desta prova. O controle
`--recovery` preservou a edição na reconexão e só a restaurou após expiração
quando a opção estava ativa. O controle `--http` manteve uma gravação em dois circuitos.

```powershell
foreach ($engine in "chromium", "firefox", "webkit") {
    dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --http-expired $engine
}
```

## 4. Módulos e eventos

`python scripts/audit_js_lifetime.py` percorreu 213 arquivos Razor da biblioteca
principal e seus parciais e inventariou chamadas em 13 módulos JS. O filtro
identificou 65 componentes com sinais diretos de interop ou registros, incluindo
55 com indícios de propriedade de recursos. Os dois casos sem marcador de descarte
foram Slider (captura de ponteiro) e DropZone (eventos locais do elemento).
A contagem textual é uma triagem. Há registros por AbortController, eventos do
próprio elemento e atalhos de duração do documento. Serviços indiretos e o
descarte individual de cada instância exigem validações adicionais.

No parallax, uma notificação enfileirada após unobserve reinseria uma cena removida
no conjunto de cenas visíveis. Antes, o teste encontrou progresso 1.0000 na cena
descartada. Agora o callback ignora alvos ausentes e desconecta o observador ao
remover a última cena. `ParallaxLifetimeTests` simula a entrega tardia em navegador
com outra cena ainda ativa. Não há vínculo demonstrado com o crescimento do heap.

## 5. Integração

`DialogValidationTests` combina DialogService, OmniDialogHost, OmniForm e OmniSelect.
Fechar o diálogo ou mudar a opção cancela a validação em andamento. Uma aprovação
tardia não submete a edição. A nova opção pode ser submetida uma única vez.
Os dois cenários bUnit passaram na suíte de 3.087 testes.

## 6. Matriz local

`pwsh -File scripts/test_critical_matrix.ps1` compila o host e os testes em Release
e gera relatórios TRX em `artifacts/critical-matrix`. Requer os motores Playwright
instalados. Use `-SkipBuild` apenas com binários atualizados. O script falha se
um motor falhar ou se uma das 11 classes ficar sem resultado aprovado.
A cobertura visual usa geometria e estilos computados. A comparação de imagens
e a auditoria geral de rotas permanecem no fluxo visual do CI.

| Motor | Geometria e tema | Comportamento | Acessibilidade | Aprovados | Duração |
| --- | ---: | ---: | ---: | ---: | ---: |
| Chromium | 17 | 31 | 18 | 66 | 1 min 16 s |
| Firefox | 17 | 31 | 18 | 66 | 2 min 02 s |
| WebKit | 17 | 31 | 18 | 66 | 1 min 40 s |

Total de 198 execuções no Windows com host Server, sem falhas ou testes ignorados.

## Continuação em 19/12/2026 sobre `2d94bb4`

### Popover

A repetição do CI do PR #162 ficou verde, mas a falha de tamanho do alvo pôde
ser reproduzida localmente com axe-core 4.10.3 em Chromium a 640 × 800.
O botão Ações media 69,1 × 36 px e o axe encontrou só 7,3 px de altura livre
na área clicável. Esperar a animação não resolveu o problema. O ajuste final
de posição deslocava o painel sobre o botão quando nenhum dos lados verticais
cabia na área disponível. O auto-flip agora testa o eixo perpendicular antes
de limitar o deslocamento. O posicionamento solicitado volta a valer com espaço.

Ocorrências em 12 aberturas consecutivas no host Server passaram de 12 para 0.
O teste `Popover_ShallowContainer_KeepsTriggerClickableAndRestoresPreferredSide`
verifica a geometria, o elemento atingido no centro do botão e o redimensionamento.
Não foram alterados a regra de acessibilidade nem o Playground. Se nenhum dos
quatro lados comportar o painel, permanece o limite do contêiner.

### Crescimento residual por transição

No Chromium, os últimos três ciclos de uma execução de 20 geraram nove snapshots.
O número de objetos nativos MediaQuerySet seguiu o mesmo padrão nas três amostras.

| Ciclo | Edição | Diálogo aberto | Lista |
| ---: | ---: | ---: | ---: |
| 18 | 74 | 74 | 76 |
| 19 | 77 | 77 | 79 |
| 20 | 80 | 80 | 82 |

Abrir o diálogo não alterou a contagem. A passagem para a lista adicionou dois
conjuntos e o retorno à edição adicionou um. As 100 referências .NET foram
liberadas. O caminho pelo StyleEngine não identifica o componente causador.
O perfil de 20 ciclos serve para diagnóstico por etapa, sem substituir o de 500.

```powershell
$folder = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --heap-phases $folder
python scripts/compare_navigation_heap.py $folder --phases
```

### DataGrid local

Com 10 mil registros em um enumerável, 100 colunas e página de 10 itens,
o teste `Register_LocalHundredColumns_ShapesOnceAndKeepsPage` contou 1.010.000
visitas antes e 10.000 depois. O registro atualiza apenas o layout no caso local
simples. Busca ativa, agrupamento e hierarquia conservam o processamento dos dados.
`Register_ActiveSearch_ReappliesPredicateToNewColumn` verifica uma nova coluna
que passa a satisfazer o termo digitado.

### Reinício do processo

`dotnet run --project benchmarks/Omni.Blazor.Interactions -c Release --no-launch-profile -- --durability`
executa duas séries de três processos com SQLite local e resposta interrompida.
Com recuperação explícita, o segundo servidor importa o identificador pendente,
confere o recibo e remove o registro sem reenviar a escrita. A exclusão falha
sem recibo ou com outro identificador. Sem recuperação, o cliente mantém o
identificador original e testa o reenvio idempotente. Em ambas as séries, o
terceiro servidor encontra a versão 2 e nenhuma pendência. O servidor é sintético
e de usuário único. As provas independentes de isolamento, interrupção antes e
depois do commit e 20 disputas concorrentes continuam no mesmo comando.
O cenário não simula o reinício de uma aplicação de produção completa.

### Descarte e matriz de regressão

O teste `Dispose_RepeatedInputAndOptionMounts_ReleasesListenersAndObservers`
monta e descarta máscara, atalhos de calendário e de seleção e painel de opções
em 25 ciclos. Verifica dois MutationObservers ativos, remove os registros e
dispara uma tecla no elemento após o descarte. A medição cobre os elementos
instrumentados, sem extrapolar para todos os listeners do documento.

O comando `pwsh -File scripts/test_critical_matrix.ps1` agora inclui os dois hosts
e os três navegadores por padrão. Para uma execução isolada, passe `-Hosts server`
ou `-Hosts wasm`. Cada relatório TRX inclui o host e o motor no nome.

| Motor | Server | Duração Server | WebAssembly | Duração WebAssembly |
| --- | ---: | ---: | ---: | ---: |
| Chromium | 68/68 | 1 min 31 s | 68/68 | 3 min 01 s |
| Firefox | 68/68 | 2 min 11 s | 68/68 | 3 min 50 s |
| WebKit | 68/68 | 1 min 53 s | 68/68 | 2 min 46 s |

Os seis relatórios TRX contêm os mesmos 68 nomes aprovados, sem falhas ou
omissões. Foram 408 execuções, incluindo os testes isolados de módulos e temas
que não dependem do host. As durações incluem navegação e inicialização, com
os dois hosts sendo testados em paralelo no Windows. Não são um benchmark de
latência. A suíte Omni.Blazor.Tests em Release aprovou 3.089 testes.
